# SiteHours domain model

SiteHours records the hours field workers spend on project work, routes weekly timesheets through supervisor approval, and rolls approved hours up into labour cost by project and cost code.

This file is the specification for session 1. Rules marked **R1, R2…** each need at least one unit test.

## Entities

### Project
| Field | Type | Notes |
|---|---|---|
| Id | int | |
| Code | string(20) | Unique, e.g. `P-1042` |
| Name | string(200) | |
| Client | string(200) | |
| Status | enum | `Planned`, `Active`, `OnHold`, `Closed` |
| StartDate | DateOnly | |
| EndDate | DateOnly? | Must be on or after StartDate |

### CostCode
A work breakdown item within a project (what the hours were spent on).

| Field | Type | Notes |
|---|---|---|
| Id | int | |
| ProjectId | int | |
| Code | string(30) | Unique within its project, e.g. `DEMO-STRUCT` |
| Description | string(200) | |
| IsActive | bool | |

### Worker
| Field | Type | Notes |
|---|---|---|
| Id | int | |
| EmployeeNumber | string(20) | Unique |
| FullName | string(200) | |
| Role | enum | `Labourer`, `Operator`, `Engineer`, `Supervisor` |
| HourlyRate | decimal(10,2) | AUD, must be > 0 |
| SupervisorId | int? | The worker who approves their timesheets |
| IsActive | bool | |

### Timesheet (aggregate root) and TimesheetLine
| Timesheet field | Type | Notes |
|---|---|---|
| Id | int | |
| WorkerId | int | |
| WeekStarting | DateOnly | Always a Monday |
| Status | enum | `Draft`, `Submitted`, `Approved`, `Rejected` |
| SubmittedAt | DateTimeOffset? | |
| ReviewedById | int? | Supervisor who approved or rejected |
| ReviewedAt | DateTimeOffset? | |
| RejectionReason | string(500)? | Required when rejected |
| Lines | list | Changed only through Timesheet methods |

| TimesheetLine field | Type | Notes |
|---|---|---|
| Id | int | |
| CostCodeId | int | |
| WorkDate | DateOnly | |
| Hours | decimal(4,2) | |
| RateAtApproval | decimal(10,2)? | Worker's rate snapshotted when the timesheet is approved |
| Notes | string(500)? | |

## Business rules

- **R1** One timesheet per worker per week.
- **R2** `WeekStarting` is a Monday, and every line's `WorkDate` falls in that Monday–Sunday week.
- **R3** Hours are greater than 0 and in quarter-hour steps (0.25).
- **R4** A worker's total hours on any one day can't exceed 24.
- **R5** Lines can only be booked to an active cost code on an `Active` project.
- **R6** Lines can only be added, changed or removed while the timesheet is `Draft` or `Rejected`. Editing a `Rejected` timesheet returns it to `Draft`.
- **R7** A timesheet needs at least one line to be submitted.
- **R8** Status transitions: `Draft → Submitted`, `Submitted → Approved`, `Submitted → Rejected`, `Rejected → Draft`. `Approved` is final; anything else is rejected.
- **R9** Only the worker's supervisor can approve or reject, and never their own timesheet.
- **R10** Rejection requires a reason.
- **R11** On approval, each line's `RateAtApproval` is set to the worker's current `HourlyRate`, so later rate changes never alter historical cost.

## Cost summary

Labour cost = sum of `Hours × RateAtApproval` over **approved** timesheet lines, grouped by project and cost code, filterable by date range and project.

## Seed data (development only)

Fictional data: 3 projects (civil works, demolition, environmental remediation), 2–3 cost codes each, 10 workers across all roles with 2 supervisors, and a few weeks of timesheets in each status.
