import { Routes } from '@angular/router';
import { Projects } from './projects/projects';
import { TimesheetWeek } from './timesheets/timesheet-week';

export const routes: Routes = [
  { path: '', redirectTo: 'timesheets', pathMatch: 'full' },
  { path: 'timesheets', component: TimesheetWeek, title: 'Timesheet · SiteHours' },
  { path: 'projects', component: Projects, title: 'Projects · SiteHours' },
];