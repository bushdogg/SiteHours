import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Project, ProjectsService } from './projects.service';

@Component({
  selector: 'app-projects',
  imports: [DatePipe],
  templateUrl: './projects.html',
  styleUrl: './projects.css',
})
export class Projects {
  private readonly service = inject(ProjectsService);

  protected readonly projects = signal<Project[]>([]);
  protected readonly error = signal<string | null>(null);

  constructor() {
    this.service.getAll().subscribe({
      next: projects => this.projects.set(projects),
      error: () => this.error.set('Could not load projects. Is the API running?'),
    });
  }

  protected activate(project: Project): void {
    this.error.set(null);
    this.service.activate(project.id).subscribe({
      // Swap the updated project into the list; the table redraws because projects is a signal.
      next: updated => this.projects.update(list => list.map(p => (p.id === updated.id ? updated : p))),
      // Your API's problem details carry a readable "detail" message.
      error: err => this.error.set(err.error?.detail ?? 'Could not activate the project.'),
    });
  }
}