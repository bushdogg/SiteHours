import { Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, Worker, problemMessage } from '../core/api.service';

@Component({
  selector: 'app-worker-admin',
  imports: [CurrencyPipe, FormsModule],
  templateUrl: './worker-admin.html',
  styleUrl: './worker-admin.css',
})
export class WorkerAdmin {
  private readonly api = inject(ApiService);

  protected readonly roles = ['Labourer', 'Operator', 'Engineer', 'Supervisor'];
  protected readonly workers = signal<Worker[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly message = signal<string | null>(null);

  // Rates being edited in the table, keyed by worker id.
  protected rateEdits: Record<number, number> = {};

  // New-worker form fields.
  protected newEmployeeNumber = '';
  protected newFullName = '';
  protected newRole = 'Labourer';
  protected newRate = 45;
  protected newSupervisorId: number | null = null;

  protected readonly supervisors = computed(() => this.workers().filter(w => w.role === 'Supervisor'));

  constructor() {
    this.load();
  }

  protected supervisorName(supervisorId: number | null): string {
    if (supervisorId === null) return '–';
    return this.workers().find(w => w.id === supervisorId)?.fullName ?? `Worker ${supervisorId}`;
  }

  protected rateChanged(worker: Worker): boolean {
    const edited = this.rateEdits[worker.id];
    return edited != null && edited !== worker.hourlyRate;
  }

  protected saveRate(worker: Worker): void {
    this.clearMessages();
    this.api.changeRate(worker.id, this.rateEdits[worker.id]).subscribe({
      next: updated => {
        this.replace(updated);
        this.message.set(
          `${updated.fullName}'s rate is now $${updated.hourlyRate.toFixed(2)}/hour. ` +
            `Already-approved timesheets keep the rate they were approved at.`,
        );
      },
      // A zero or negative rate is refused by the API (Worker.ChangeRate); show its message.
      error: err => this.error.set(problemMessage(err, 'Could not change the rate.')),
    });
  }

  protected addWorker(): void {
    this.clearMessages();
    this.api
      .createWorker({
        employeeNumber: this.newEmployeeNumber,
        fullName: this.newFullName,
        role: this.newRole,
        hourlyRate: this.newRate,
        supervisorId: this.newSupervisorId,
      })
      .subscribe({
        next: created => {
          this.workers.update(list => [...list, created].sort((a, b) => a.employeeNumber.localeCompare(b.employeeNumber)));
          this.rateEdits[created.id] = created.hourlyRate;
          this.message.set(`Added ${created.fullName}.`);
          this.newEmployeeNumber = '';
          this.newFullName = '';
        },
        // Duplicate employee number -> 409, missing name -> 400: the API explains which.
        error: err => this.error.set(problemMessage(err, 'Could not add the worker.')),
      });
  }

  private load(): void {
    this.api.getWorkers().subscribe({
      next: workers => {
        this.workers.set(workers);
        this.rateEdits = Object.fromEntries(workers.map(w => [w.id, w.hourlyRate]));
      },
      error: err => this.error.set(problemMessage(err, 'Could not load workers. Is the API running?')),
    });
  }

  private replace(updated: Worker): void {
    this.workers.update(list => list.map(w => (w.id === updated.id ? updated : w)));
    this.rateEdits[updated.id] = updated.hourlyRate;
  }

  private clearMessages(): void {
    this.error.set(null);
    this.message.set(null);
  }
}