import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Project } from '../projects/projects.service';

// These interfaces mirror the .NET API's response records (JSON is camelCase).
export interface Worker {
  id: number;
  employeeNumber: string;
  fullName: string;
  role: string;
  hourlyRate: number;
  supervisorId: number | null;
  isActive: boolean;
}

export interface CostCode {
  id: number;
  projectId: number;
  code: string;
  description: string;
  isActive: boolean;
}

export interface TimesheetLine {
  id: number;
  costCodeId: number;
  workDate: string;
  hours: number;
  rateAtApproval: number | null;
  cost: number | null;
  notes: string | null;
}

export interface Timesheet {
  id: number;
  workerId: number;
  weekStarting: string;
  status: string;
  totalHours: number;
  submittedAt: string | null;
  reviewedById: number | null;
  reviewedAt: string | null;
  rejectionReason: string | null;
  lines: TimesheetLine[];
}

export interface LabourCostRow {
  projectId: number;
  projectCode: string;
  costCode: string;
  hours: number;
  cost: number;
}

export interface AddLineRequest {
  costCodeId: number;
  workDate: string;
  hours: number;
  notes: string | null;
}

export interface CreateWorkerRequest {
  employeeNumber: string;
  fullName: string;
  role: string;
  hourlyRate: number;
  supervisorId: number | null;
}

/** Pulls the readable message out of the API's problem-details error responses. */
export function problemMessage(err: unknown, fallback: string): string {
  const e = err as { error?: { detail?: string; title?: string } };
  return e?.error?.detail ?? e?.error?.title ?? fallback;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  getProjects(): Observable<Project[]> {
    return this.http.get<Project[]>('/api/projects');
  }

  getCostCodes(projectId: number): Observable<CostCode[]> {
    return this.http.get<CostCode[]>(`/api/projects/${projectId}/cost-codes`);
  }

  getWorkers(): Observable<Worker[]> {
    return this.http.get<Worker[]>('/api/workers');
  }

  createWorker(worker: CreateWorkerRequest): Observable<Worker> {
    return this.http.post<Worker>('/api/workers', worker);
  }

  changeRate(workerId: number, hourlyRate: number): Observable<Worker> {
    return this.http.put<Worker>(`/api/workers/${workerId}/rate`, { hourlyRate });
  }

  getTimesheets(filter: { workerId?: number; status?: string } = {}): Observable<Timesheet[]> {
    let params = new HttpParams();
    if (filter.workerId != null) params = params.set('workerId', filter.workerId);
    if (filter.status != null) params = params.set('status', filter.status);
    return this.http.get<Timesheet[]>('/api/timesheets', { params });
  }

  createTimesheet(workerId: number, weekStarting: string): Observable<Timesheet> {
    return this.http.post<Timesheet>('/api/timesheets', { workerId, weekStarting });
  }

  addLine(timesheetId: number, line: AddLineRequest): Observable<Timesheet> {
    return this.http.post<Timesheet>(`/api/timesheets/${timesheetId}/lines`, line);
  }

  removeLine(timesheetId: number, lineId: number): Observable<Timesheet> {
    return this.http.delete<Timesheet>(`/api/timesheets/${timesheetId}/lines/${lineId}`);
  }

  submit(timesheetId: number): Observable<Timesheet> {
    return this.http.post<Timesheet>(`/api/timesheets/${timesheetId}/submit`, null);
  }

  approve(timesheetId: number, approverId: number): Observable<Timesheet> {
    return this.http.post<Timesheet>(`/api/timesheets/${timesheetId}/approve`, { approverId });
  }

  reject(timesheetId: number, reviewerId: number, reason: string): Observable<Timesheet> {
    return this.http.post<Timesheet>(`/api/timesheets/${timesheetId}/reject`, { reviewerId, reason });
  }

  getLabourCost(filter: { from?: string; to?: string; projectId?: number } = {}): Observable<LabourCostRow[]> {
    let params = new HttpParams();
    if (filter.from) params = params.set('from', filter.from);
    if (filter.to) params = params.set('to', filter.to);
    if (filter.projectId != null) params = params.set('projectId', filter.projectId);
    return this.http.get<LabourCostRow[]>('/api/reports/labour-cost', { params });
  }
}
