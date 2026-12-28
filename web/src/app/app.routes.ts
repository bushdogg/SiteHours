import { Routes } from '@angular/router';
import { Approvals } from './approvals/approvals';
import { Projects } from './projects/projects';
import { Report } from './report/report';
import { TimesheetWeek } from './timesheets/timesheet-week';

export const routes: Routes = [
  { path: '', redirectTo: 'timesheets', pathMatch: 'full' },
  { path: 'timesheets', component: TimesheetWeek, title: 'Timesheet · SiteHours' },
  { path: 'approvals', component: Approvals, title: 'Approvals · SiteHours' },
  { path: 'report', component: Report, title: 'Labour cost · SiteHours' },
  { path: 'projects', component: Projects, title: 'Projects · SiteHours' },
];