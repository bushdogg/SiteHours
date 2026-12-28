import { Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, LabourCostRow, problemMessage } from '../core/api.service';
import { Project } from '../projects/projects.service';

@Component({
  selector: 'app-report',
  imports: [CurrencyPipe, DecimalPipe, FormsModule],
  templateUrl: './report.html',
  styleUrl: './report.css',
})
export class Report {
  private readonly api = inject(ApiService);

  protected readonly projects = signal<Project[]>([]);
  protected readonly rows = signal<LabourCostRow[]>([]);
  protected readonly loaded = signal(false);
  protected readonly error = signal<string | null>(null);

  // Filter fields, bound to the form with ngModel. Date inputs give yyyy-MM-dd strings.
  protected from = '';
  protected to = '';
  protected projectId: number | null = null;

  protected readonly totalHours = computed(() => this.rows().reduce((total, r) => total + r.hours, 0));
  protected readonly totalCost = computed(() => this.rows().reduce((total, r) => total + r.cost, 0));
  private readonly maxCost = computed(() => Math.max(0, ...this.rows().map(r => r.cost)));

  constructor() {
    this.api.getProjects().subscribe({
      next: projects => this.projects.set(projects),
      error: err => this.error.set(problemMessage(err, 'Could not load projects. Is the API running?')),
    });
    this.run();
  }

  protected run(): void {
    this.error.set(null);
    this.api
      .getLabourCost({
        from: this.from || undefined,
        to: this.to || undefined,
        projectId: this.projectId ?? undefined,
      })
      .subscribe({
        next: rows => {
          this.rows.set(rows);
          this.loaded.set(true);
        },
        error: err => this.error.set(problemMessage(err, 'Could not load the report.')),
      });
  }

  protected clear(): void {
    this.from = '';
    this.to = '';
    this.projectId = null;
    this.run();
  }

  /** Bar length as a percentage of the most expensive row. */
  protected barWidth(row: LabourCostRow): number {
    const max = this.maxCost();
    return max > 0 ? (row.cost / max) * 100 : 0;
  }
}