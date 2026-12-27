import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

// Matches ProjectResponse in the .NET API (JSON uses camelCase).
export interface Project {
  id: number;
  code: string;
  name: string;
  client: string;
  status: string;
  startDate: string;
  endDate: string | null;
}

@Injectable({ providedIn: 'root' })
export class ProjectsService {
  private readonly http = inject(HttpClient);

  getAll(): Observable<Project[]> {
    return this.http.get<Project[]>('/api/projects');
  }

  activate(id: number): Observable<Project> {
    return this.http.post<Project>(`/api/projects/${id}/activate`, null);
  }
}