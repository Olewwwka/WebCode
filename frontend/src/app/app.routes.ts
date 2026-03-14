import { Routes } from '@angular/router';
import { authRoutes } from './features/auth/auth.routes';
import { mainRoutes } from './features/main/main.routes';
import { adminRoutes } from './features/admin/admin.routes';
import { authGuard } from './core/guards/auth.guard';
import { ProfileComponent } from './shared/components/profile/profile.component';

export const routes: Routes = [
  {
    path: '',
    redirectTo: '/home',
    pathMatch: 'full'
  },
  {
    path: 'profile',
    component: ProfileComponent,
    canActivate: [authGuard]
  },
  {
    path: 'profile/:id',
    component: ProfileComponent,
    canActivate: [authGuard]
  },
  ...authRoutes,
  ...mainRoutes,
  ...adminRoutes
];