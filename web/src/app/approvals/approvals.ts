import { Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, Timesheet, Worker, problemMessage } from '../core/api.service';
import { addDays } from '../core/dates';

@Component({
  selector: 'app-approvals',
  imports: [DatePipe, FormsModule],
  templateUrl: './approvals.html',
  styleUrl: './approvals.css',
})
export class Approvals {
  private readonly api = inject(ApiService);

  protected readonly workers = signal<Worker[]>([]);
  protected readonly submitted = signal<Timesheet[]>([]);
  protected readonly supervisorId = signal<number | null>(null);
  protected readonly showAll = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);

  // Rejection reason typed for each timesheet, keyed by timesheet id.
  protected reasons: Record<number, string> = {};

  protected readonly supervisors = computed(() => this.workers().filter(w => w.role === 'Supervisor'));

  // The selected supervisor's team only, unless "show all" is ticked.
  protected readonly visible = computed(() => {
    const supervisorId = this.supervisorId();
    if (supervisorId === null) return [];
    if (this.showAll()) return this.submitted();
    return this.submitted().filter(t => this.worker(t.workerId)?.supervisorId === supervisorId);
  });

  constructor() {
    this.api.getWorkers().subscribe({
      next: workers => this.workers.set(workers),
      error: err => this.fail(err, 'Could not load workers. Is the API running?'),
    });
    this.loadSubmitted();
  }

  protected worker(workerId: number): Worker | undefined {
    return this.workers().find(w => w.id === workerId);
  }

  /** Hours per day, Monday to Sunday, for the little summary on each card. */
  protected dailyHours(timesheet: Timesheet): { day: string; hours: number }[] {
    return Array.from({ length: 7 }, (_, i) => {
      const day = addDays(timesheet.weekStarting, i);
      const hours = timesheet.lines.filter(l => l.workDate === day).reduce((total, l) => total + l.hours, 0);
      return { day, hours };
    });
  }

  protected approve(timesheet: Timesheet): void {
    const supervisorId = this.supervisorId();
    if (supervisorId === null) return;
    this.clearMessages();
    this.api.approve(timesheet.id, supervisorId).subscribe({
      next: () => this.done(timesheet, 'Approved'),
      error: err => this.fail(err, 'Could not approve the timesheet.'),
    });
  }

  protected reject(timesheet: Timesheet): void {
    const supervisorId = this.supervisorId();
    if (supervisorId === null) return;
    this.clearMessages();
    // Send the reason as typed: an empty one is refused by the API (rule R10), and we show its message.
    this.api.reject(timesheet.id, supervisorId, this.reasons[timesheet.id] ?? '').subscribe({
      next: () => this.done(timesheet, 'Rejected'),
      error: err => this.fail(err, 'Could not reject the timesheet.'),
    });
  }

  private done(timesheet: Timesheet, action: string): void {
    // Take it off the list: it's no longer waiting for review.
    this.submitted.update(list => list.filter(t => t.id !== timesheet.id));
    const name = this.worker(timesheet.workerId)?.fullName ?? `Worker ${timesheet.workerId}`;
    this.message.set(`${action} ${name}'s timesheet for the week of ${timesheet.weekStarting}.`);
  }

  private loadSubmitted(): void {
    this.api.getTimesheets({ status: 'Submitted' }).subscribe({
      next: timesheets => this.submitted.set(timesheets),
      error: err => this.fail(err, 'Could not load submitted timesheets.'),
    });
  }

  private clearMessages(): void {
    this.error.set(null);
    this.message.set(null);
  }

  private fail(err: unknown, fallback: string): void {
    this.error.set(problemMessage(err, fallback));
  }
}