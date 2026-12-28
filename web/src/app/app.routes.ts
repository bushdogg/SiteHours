import { Routes } from '@angular/router';
import { Approvals } from './approvals/approvals';
import { Projects } from './projects/projects';
import { TimesheetWeek } from './timesheets/timesheet-week';

export const routes: Routes = [
  { path: '', redirectTo: 'timesheets', pathMatch: 'full' },
  { path: 'timesheets', component: TimesheetWeek, title: 'Timesheet · SiteHours' },
  { path: 'approvals', component: Approvals, title: 'Approvals · SiteHours' },
  { path: 'projects', component: Projects, title: 'Projects · SiteHours' },
];