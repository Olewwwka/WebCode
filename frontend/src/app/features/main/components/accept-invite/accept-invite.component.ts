import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { ProjectService } from '../../services/project.service';
import { InviteService } from '../../services/invite.service';
import { ProjectDto } from '../../models/project.dto';
import { ProjectMemberDto } from '../../models/member.dto';
import { TuiAlertService } from '@taiga-ui/core';

@Component({
  selector: 'app-accept-invite',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './accept-invite.component.html',
  styleUrl: './accept-invite.component.scss'
})
export class AcceptInviteComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private projectService = inject(ProjectService);
  private inviteService = inject(InviteService);
  private alerts = inject(TuiAlertService);

  token: string = '';
  project: ProjectDto | null = null;
  isLoading = false;
  isAccepting = false;

  ngOnInit(): void {
    this.route.queryParams.subscribe(params => {
      this.token = params['token'];
      if (this.token) {
        this.loadProjectInfo();
      }
    });
  }

  loadProjectInfo(): void {


  }

  acceptInvite(): void {
    if (!this.token) {
      this.alerts.open('Токен приглашения не найден', { label: 'Ошибка' }).subscribe();
      return;
    }

    this.isAccepting = true;
    this.inviteService.acceptInvite({ token: this.token }).subscribe({
      next: (member: ProjectMemberDto) => {
        this.alerts.open('Приглашение принято! Вы добавлены в проект.', { label: 'Успех' }).subscribe();

        this.router.navigate(['/projects', member.projectId]);
      },
      error: (error: any) => {
        console.error('Error accepting invite:', error);
        this.isAccepting = false;
        this.alerts.open(
          error.error?.message || 'Ошибка при принятии приглашения',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  declineInvite(): void {

    this.alerts.open('Функция отклонения приглашения по токену будет реализована позже', { label: 'Информация' }).subscribe();
  }
}

