import { Component, OnInit, OnDestroy, signal, inject, effect, ViewEncapsulation } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { NotificationService } from '../../services/notification.service';
import { NotificationSignalRService } from '../../services/notification-signalr.service';
import { NotificationDto, NotificationStatus } from '../../models/notification.dto';
import { InviteService } from '../../services/invite.service';
import { ProjectService } from '../../services/project.service';
import { ProjectDto, ProjectLanguage } from '../../models/project.dto';
import { ProjectMemberDto } from '../../models/member.dto';
import { Subject, takeUntil } from 'rxjs';
import { TuiAlertService } from '@taiga-ui/core';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './notifications.component.html',
  styleUrl: './notifications.component.scss',
  encapsulation: ViewEncapsulation.None
})
export class NotificationsComponent implements OnInit, OnDestroy {
  private notificationService = inject(NotificationService);
  private signalRService = inject(NotificationSignalRService);
  private inviteService = inject(InviteService);
  private projectService = inject(ProjectService);
  private router = inject(Router);
  private alerts = inject(TuiAlertService);
  private destroy$ = new Subject<void>();

  notifications = signal<NotificationDto[]>([]);
  unreadCount = signal<number>(0);
  isLoading = signal<boolean>(false);
  isOpen = signal<boolean>(false);
  selectedStatus: NotificationStatus | null = null;


  expandedNotifications = signal<Set<string>>(new Set());
  projectInfoCache = signal<Map<string, ProjectDto>>(new Map());
  memberCountCache = signal<Map<string, number>>(new Map());
  loadingProjectInfo = signal<Set<string>>(new Set());

  constructor() {


    effect(() => {
      const signalRNotifications = this.signalRService.notifications();


      if (signalRNotifications.length > 0) {
        const currentNotifications = this.notifications();
        const lastNotification = signalRNotifications[0]; 


        const exists = currentNotifications.some(n => n.id === lastNotification.id || n.eventId === lastNotification.eventId);
        if (!exists) {
          this.notifications.update(current => [lastNotification, ...current]);

          this.unreadCount.update(count => count + 1);
        }
      }
    });



  }

  ngOnInit(): void {
    this.loadNotifications();
    this.loadUnreadCount();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  togglePanel(): void {
    this.isOpen.update(open => !open);
    if (this.isOpen() && this.notifications().length === 0) {
      this.loadNotifications();
    }
  }

  loadNotifications(status?: NotificationStatus): void {
    this.isLoading.set(true);
    this.selectedStatus = status ?? null;

    this.notificationService.getNotifications(status, 50)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (notifications) => {
          this.notifications.set(notifications);
          this.isLoading.set(false);
        },
        error: (err) => {
          console.error('Error loading notifications:', err);
          this.isLoading.set(false);
        }
      });
  }

  loadUnreadCount(): void {
    this.notificationService.getUnreadCount()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response) => {
          this.unreadCount.set(response.count);
        },
        error: (err) => {
          console.error('Error loading unread count:', err);
        }
      });
  }

  async markAsRead(notification: NotificationDto): Promise<void> {
    if (notification.status === NotificationStatus.Read) {
      return;
    }

    try {
      await this.notificationService.markAsRead(notification.id).toPromise();
      notification.status = NotificationStatus.Read;
      notification.readAt = new Date().toISOString();
      this.notifications.update(notifications =>
        notifications.map(n => n.id === notification.id ? notification : n)
      );

      this.unreadCount.update(count => Math.max(0, count - 1));

      this.loadUnreadCount();
    } catch (err) {
      console.error('Error marking notification as read:', err);
    }
  }

  async markAllAsRead(): Promise<void> {
    try {
      await this.notificationService.markAllAsRead().toPromise();
      this.notifications.update(notifications =>
        notifications.map(n => ({
          ...n,
          status: NotificationStatus.Read,
          readAt: new Date().toISOString()
        }))
      );
      this.unreadCount.set(0);
    } catch (err) {
      console.error('Error marking all notifications as read:', err);
    }
  }

  getNotificationIcon(type: string): string {
    const iconMap: Record<string, string> = {
      'chat.mentioned': '💬',
      'chat.thread.reply': '💭',
      'chat.member.invited': '➕',
      'chat.member.removed': '➖',
      'project.invitation.created': 'mail',
      'project.invitation.accepted': 'mail',
      'project.invitation.declined': 'mail',
      'project.member.added': '👤',
      'project.member.removed': '🚫',
      'project.member.role.changed': '🔑',
      'project.broadcast': '📢',
      'friend.request.sent': '👋',
      'friend.request.accepted': '🤝',
      'friend.request.declined': '👎'
    };
    return iconMap[type] || 'bell';
  }

  formatDate(dateString: string): string {
    const date = new Date(dateString);
    const now = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffMins = Math.floor(diffMs / 60000);
    const diffHours = Math.floor(diffMs / 3600000);
    const diffDays = Math.floor(diffMs / 86400000);

    if (diffMins < 1) return 'только что';
    if (diffMins < 60) return `${diffMins} мин назад`;
    if (diffHours < 24) return `${diffHours} ч назад`;
    if (diffDays < 7) return `${diffDays} дн назад`;
    return date.toLocaleDateString('ru-RU');
  }

  isProjectInvite(notification: NotificationDto): boolean {
    return notification.type === 'project.invitation.created' || 
           notification.type === 'ProjectInvite';
  }

  toggleExpand(notification: NotificationDto): void {
    const expanded = this.expandedNotifications();
    if (expanded.has(notification.id)) {
      expanded.delete(notification.id);
    } else {
      expanded.add(notification.id);

      this.loadProjectInfo(notification);
    }
    this.expandedNotifications.set(new Set(expanded));
  }

  isExpanded(notificationId: string): boolean {
    return this.expandedNotifications().has(notificationId);
  }

  private loadProjectInfo(notification: NotificationDto): void {

    let projectId: string | null = null;

    if (notification.entityType === 'Project' && notification.entityId) {
      projectId = notification.entityId;
    } else if (notification.metadata) {
      try {
        const metadata = typeof notification.metadata === 'string' 
          ? JSON.parse(notification.metadata) 
          : notification.metadata;
        projectId = metadata.projectId || metadata.inviteId || null;
      } catch {

        const match = notification.metadata.match(/projectId["\s:]+([^"}\s]+)/);
        if (match) {
          projectId = match[1];
        }
      }
    }

    if (!projectId || this.projectInfoCache().has(projectId)) {
      return;
    }

    if (this.loadingProjectInfo().has(projectId)) {
      return;
    }

    this.loadingProjectInfo.update(loading => new Set(loading).add(projectId!));


    this.projectService.getProjectById(projectId).subscribe({
      next: (project) => {
        this.projectInfoCache.update(cache => {
          const newCache = new Map(cache);
          newCache.set(projectId!, project);
          return newCache;
        });


        this.projectService.getMembers(projectId).subscribe({
          next: (members) => {
            this.memberCountCache.update(cache => {
              const newCache = new Map(cache);
              newCache.set(projectId!, members.length);
              return newCache;
            });
          },
          error: () => {
            this.memberCountCache.update(cache => {
              const newCache = new Map(cache);
              newCache.set(projectId!, 0);
              return newCache;
            });
          }
        });
      },
      error: () => {

      },
      complete: () => {
        this.loadingProjectInfo.update(loading => {
          const newLoading = new Set(loading);
          newLoading.delete(projectId!);
          return newLoading;
        });
      }
    });
  }

  getProjectInfo(notification: NotificationDto): ProjectDto | null {
    let projectId: string | null = null;

    if (notification.entityType === 'Project' && notification.entityId) {
      projectId = notification.entityId;
    } else if (notification.metadata) {
      try {
        const metadata = typeof notification.metadata === 'string' 
          ? JSON.parse(notification.metadata) 
          : notification.metadata;
        projectId = metadata.projectId || metadata.inviteId || null;
      } catch {
        const match = notification.metadata.match(/projectId["\s:]+([^"}\s]+)/);
        if (match) {
          projectId = match[1];
        }
      }
    }

    if (!projectId) return null;
    return this.projectInfoCache().get(projectId) || null;
  }

  getMemberCount(notification: NotificationDto): number {
    let projectId: string | null = null;

    if (notification.entityType === 'Project' && notification.entityId) {
      projectId = notification.entityId;
    } else if (notification.metadata) {
      try {
        const metadata = typeof notification.metadata === 'string' 
          ? JSON.parse(notification.metadata) 
          : notification.metadata;
        projectId = metadata.projectId || metadata.inviteId || null;
      } catch {
        const match = notification.metadata.match(/projectId["\s:]+([^"}\s]+)/);
        if (match) {
          projectId = match[1];
        }
      }
    }

    if (!projectId) return 0;
    return this.memberCountCache().get(projectId) || 0;
  }

  isLoadingProjectInfo(notification: NotificationDto): boolean {
    let projectId: string | null = null;

    if (notification.entityType === 'Project' && notification.entityId) {
      projectId = notification.entityId;
    } else if (notification.metadata) {
      try {
        const metadata = typeof notification.metadata === 'string' 
          ? JSON.parse(notification.metadata) 
          : notification.metadata;
        projectId = metadata.projectId || metadata.inviteId || null;
      } catch {
        const match = notification.metadata.match(/projectId["\s:]+([^"}\s]+)/);
        if (match) {
          projectId = match[1];
        }
      }
    }

    if (!projectId) return false;
    return this.loadingProjectInfo().has(projectId);
  }

  getLanguageName(language: ProjectLanguage): string {
    const languages: { [key in ProjectLanguage]: string } = {
      [ProjectLanguage.CSharp]: 'C#',
      [ProjectLanguage.NodeJS]: 'Node.js',
      [ProjectLanguage.CPlus]: 'C++',
      [ProjectLanguage.Java]: 'Java',
      [ProjectLanguage.Python]: 'Python',
      [ProjectLanguage.Go]: 'Go',
      [ProjectLanguage.Rust]: 'Rust'
    };
    return languages[language] || 'Unknown';
  }

  getInviteId(notification: NotificationDto): string | null {
    if (notification.metadata) {
      try {
        const metadata = typeof notification.metadata === 'string' 
          ? JSON.parse(notification.metadata) 
          : notification.metadata;
        return metadata.inviteId || metadata.id || null;
      } catch {
        const match = notification.metadata.match(/inviteId["\s:]+([^"}\s]+)/);
        if (match) {
          return match[1];
        }
      }
    }
    return notification.entityId || null;
  }

  acceptInvite(notification: NotificationDto): void {

    let token: string | null = null;
    if (notification.metadata) {
      try {
        const metadata = typeof notification.metadata === 'string' 
          ? JSON.parse(notification.metadata) 
          : notification.metadata;
        token = metadata.token || null;
      } catch {

      }
    }


    if (!token) {
      const inviteId = this.getInviteId(notification);
      if (inviteId) {

        this.inviteService.getIncomingInvites().subscribe({
          next: (invites) => {
            const invite = invites.find(i => i.id === inviteId);
            if (invite && invite.status === 1) { 



              this.alerts.open('Для принятия приглашения необходим токен. Пожалуйста, используйте ссылку из приглашения.', { label: 'Информация' }).subscribe();
            } else {
              this.alerts.open('Приглашение не найдено или уже обработано', { label: 'Ошибка' }).subscribe();
            }
          },
          error: () => {
            this.alerts.open('Не удалось загрузить список приглашений. Пожалуйста, используйте ссылку из приглашения.', { label: 'Ошибка' }).subscribe();
          }
        });
      } else {
        this.alerts.open('Токен приглашения не найден. Пожалуйста, используйте ссылку из приглашения.', { label: 'Ошибка' }).subscribe();
      }
      return;
    }

    this.inviteService.acceptInvite({ token }).subscribe({
      next: (member: ProjectMemberDto) => {
        this.alerts.open('Приглашение принято! Вы добавлены в проект.', { label: 'Успех' }).subscribe();

        this.notifications.update(notifications => 
          notifications.filter(n => n.id !== notification.id)
        );
        this.unreadCount.update(count => Math.max(0, count - 1));

        this.router.navigate(['/projects', member.projectId]);
      },
      error: (error: any) => {
        console.error('Error accepting invite:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при принятии приглашения',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  declineInvite(notification: NotificationDto): void {
    const inviteId = this.getInviteId(notification);
    if (!inviteId) {
      this.alerts.open('Не удалось найти идентификатор приглашения', { label: 'Ошибка' }).subscribe();
      return;
    }

    this.inviteService.declineInvite(inviteId).subscribe({
      next: () => {
        this.alerts.open('Приглашение отклонено', { label: 'Успех' }).subscribe();

        this.notifications.update(notifications => 
          notifications.filter(n => n.id !== notification.id)
        );
        this.unreadCount.update(count => Math.max(0, count - 1));
      },
      error: (error: any) => {
        console.error('Error declining invite:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при отклонении приглашения',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }
}
