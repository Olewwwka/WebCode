import { Routes } from '@angular/router';
import { HomeComponent } from './components/home/home.component';
import { authGuard } from '../../core/guards/auth.guard';

export const mainRoutes: Routes = [
  {
    path: 'home',
    component: HomeComponent,
    canActivate: [authGuard] 
  }
];