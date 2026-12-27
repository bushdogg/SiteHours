import { Routes } from '@angular/router';
import { Projects } from './projects/projects';

export const routes: Routes = [
  { path: '', redirectTo: 'projects', pathMatch: 'full' },
  { path: 'projects', component: Projects, title: 'Projects · SiteHours' },
];