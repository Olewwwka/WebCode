import { Routes } from '@angular/router';
import { HomeComponent } from './components/home/home.component';
import { ProjectDetailsComponent } from './components/project-details/project-details.component';
import { EditProjectComponent } from './components/edit-project/edit-project.component';
import { AcceptInviteComponent } from './components/accept-invite/accept-invite.component';
import { ChatComponent } from './components/chat/chat.component';
import { authGuard } from '../../core/guards/auth.guard';

export const mainRoutes: Routes = [
  {
    path: 'home',
    component: HomeComponent,
    canActivate: [authGuard] 
  },
  {
    path: 'invites/accept',
    component: AcceptInviteComponent,
    canActivate: [authGuard]
  },
  {
    path: 'projects/:id',
    component: ProjectDetailsComponent,
    canActivate: [authGuard]
  },
  {
    path: 'projects/:id/edit',
    component: EditProjectComponent,
    canActivate: [authGuard]
  },
  {
    path: 'chats',
    component: ChatComponent,
    canActivate: [authGuard]
  }
];