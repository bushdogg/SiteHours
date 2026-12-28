import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin, map, of, switchMap } from 'rxjs';
import { ApiService, Timesheet, TimesheetLine, Worker, problemMessage } from '../core/api.service';
import { addDays, mondayOf } from '../core/dates';

interface CostCodeOption {
  id: number;
  label: string;
}

const sumHours = (lines: TimesheetLine[]) => lines.reduce((total, line) => total + line.hours, 0);

@Component({
  selector: 'app-timesheet-week',
  imports: [DatePipe, FormsModule],
  templateUrl: './timesheet-week.html',
  styleUrl: './timesheet-week.css',
})
export class TimesheetWeek {
  private readonly api = inject(ApiService);

  protected readonly workers = signal<Worker[]>([]);
  protected readonly costCodes = signal<CostCodeOption[]>([]);
  protected readonly workerId = signal<number | null>(null);
  protected readonly week = signal(mondayOf(new Date()));
  protected readonly timesheet = signal<Timesheet | null>(null);
  protected readonly error = signal<string | null>(null);

  // Add-hours form fields, bound to the inputs with ngModel.
  protected newCostCodeId: number | null = null;
  protected newDay = this.week();
  protected newHours = 8;
  protected newNotes = '';

  // Computed values recalculate automatically whenever the signals they read change.
  protected readonly days = computed(() => Array.from({ length: 7 }, (_, i) => addDays(this.week(), i)));

  protected readonly canEdit = computed(() => {
    const status = this.timesheet()?.status;
    return status === 'Draft' || status === 'Rejected';
  });

  // One grid row per cost code, with hours per day and a row total.
  protected readonly rows = computed(() => {
    const timesheet = this.timesheet();
    if (!timesheet) return [];
    const costCodeIds = [...new Set(timesheet.lines.map(l => l.costCodeId))];
    return costCodeIds.map(costCodeId => {
      const lines = timesheet.lines.filter(l => l.costCodeId === costCodeId);
      return {
        costCodeId,
        label: this.costCodeLabel(costCodeId),
        hours: this.days().map(day => sumHours(lines.filter(l => l.workDate === day))),
        total: sumHours(lines),
      };
    });
  });

  protected readonly dayTotals = computed(() => {
    const lines = this.timesheet()?.lines ?? [];
    return this.days().map(day => sumHours(lines.filter(l => l.workDate === day)));
  });

  constructor() {
    this.api.getWorkers().subscribe({
      next: workers => this.workers.set(workers.filter(w => w.isActive)),
      error: err => this.fail(err, 'Could not load workers. Is the API running?'),
    });

    // Cost codes from every active project, labelled "P-1042 · CIV-EARTH – Earthworks".
    this.api
      .getProjects()
      .pipe(
        switchMap(projects => {
          const active = projects.filter(p => p.status === 'Active');
          if (active.length === 0) return of<CostCodeOption[]>([]);
          return forkJoin(
            active.map(project =>
              this.api.getCostCodes(project.id).pipe(
                map(codes =>
                  codes
                    .filter(c => c.isActive)
                    .map(c => ({ id: c.id, label: `${project.code} · ${c.code} – ${c.description}` })),
                ),
              ),
            ),
          ).pipe(map(groups => groups.flat()));
        }),
      )
      .subscribe({
        next: options => this.costCodes.set(options),
        error: err => this.fail(err, 'Could not load cost codes.'),
      });
  }

  protected costCodeLabel(costCodeId: number): string {
    return this.costCodes().find(c => c.id === costCodeId)?.label ?? `Cost code ${costCodeId}`;
  }

  protected selectWorker(workerId: number): void {
    this.workerId.set(workerId);
    this.load();
  }

  protected changeWeek(days: number): void {
    this.week.update(week => addDays(week, days));
    this.newDay = this.week();
    this.load();
  }

  protected create(): void {
    const workerId = this.workerId();
    if (workerId === null) return;
    this.error.set(null);
    this.api.createTimesheet(workerId, this.week()).subscribe({
      next: timesheet => this.timesheet.set(timesheet),
      error: err => this.fail(err, 'Could not create the timesheet.'),
    });
  }

  protected addLine(): void {
    const timesheet = this.timesheet();
    if (!timesheet || this.newCostCodeId === null) return;
    this.error.set(null);
    this.api
      .addLine(timesheet.id, {
        costCodeId: this.newCostCodeId,
        workDate: this.newDay,
        hours: this.newHours,
        notes: this.newNotes.trim() || null,
      })
      .subscribe({
        next: updated => {
          this.timesheet.set(updated);
          this.newNotes = '';
        },
        error: err => this.fail(err, 'Could not add the hours.'),
      });
  }

  protected removeLine(lineId: number): void {
    const timesheet = this.timesheet();
    if (!timesheet) return;
    this.error.set(null);
    this.api.removeLine(timesheet.id, lineId).subscribe({
      next: updated => this.timesheet.set(updated),
      error: err => this.fail(err, 'Could not remove the line.'),
    });
  }

  protected submit(): void {
    const timesheet = this.timesheet();
    if (!timesheet) return;
    this.error.set(null);
    this.api.submit(timesheet.id).subscribe({
      next: updated => this.timesheet.set(updated),
      error: err => this.fail(err, 'Could not submit the timesheet.'),
    });
  }

  private load(): void {
    const workerId = this.workerId();
    if (workerId === null) return;
    this.error.set(null);
    const week = this.week();
    this.api.getTimesheets({ workerId }).subscribe({
      next: timesheets => this.timesheet.set(timesheets.find(t => t.weekStarting === week) ?? null),
      error: err => this.fail(err, 'Could not load the timesheet.'),
    });
  }

  private fail(err: unknown, fallback: string): void {
    this.error.set(problemMessage(err, fallback));
  }
}