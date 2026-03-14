import { Routes } from '@angular/router';
import { adminGuard } from '../../core/guards/admin.guard';
import { authGuard } from '../../core/guards/auth.guard';

export const adminRoutes: Routes = [
  {
    path: 'admin',
    canActivate: [authGuard, adminGuard],
    children: [
      {
        path: '',
        redirectTo: 'users',
        pathMatch: 'full'
      },
      {
        path: 'users',
        loadComponent: () => import('./components/admin-users/admin-users.component').then(m => m.AdminUsersComponent)
      },
      {
        path: 'projects',
        loadComponent: () => import('./components/admin-projects/admin-projects.component').then(m => m.AdminProjectsComponent)
      },
      {
        path: 'logs',
        loadComponent: () => import('./components/admin-logs/admin-logs.component').then(m => m.AdminLogsComponent)
      }
    ]
  }
];
