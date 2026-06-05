import { Component, signal, OnInit, OnDestroy, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, of } from 'rxjs';
import { debounceTime, distinctUntilChanged, switchMap, takeUntil } from 'rxjs/operators';
import { ProjectService } from '../../services/project.service';
import { ProjectDto, ProjectLanguage } from '../../models/project.dto';
import { ProjectMemberDto, ProjectMemberRole, getPermissionNames } from '../../models/member.dto';
import { ProjectHistoryDto, getActionName } from '../../models/history.dto';
import { AuthService } from '../../../auth/services/auth.service';
import { UsersService } from '../../../../shared/services/users.service';
import { UploadService } from '../../../../shared/services/upload.service';
import { SearchUser } from '../../../../shared/components/models/search-user';
import { UserProfile } from '../../../../shared/components/models/user-profile.model';
import { InviteService } from '../../services/invite.service';
import { ProjectInviteDto } from '../../models/invite.dto';
import { ProjectSignalRService, ProjectUpdatedEvent, ProjectMemberAddedEvent, ProjectMemberRemovedEvent, ProjectMemberRoleChangedEvent, InviteStatusChangedEvent } from '../../services/project-signalr.service';
import { TuiAlertService } from '@taiga-ui/core';
import { ProjectFilesExplorerComponent } from '../project-files-explorer/project-files-explorer.component';
import { CollaborationSignalRService } from '../../services/collaboration-signalr.service';
import { ParticipantDto } from '../../models/collaboration.dto';

@Component({
  selector: 'app-project-details',
  standalone: true,
  imports: [CommonModule, FormsModule, ProjectFilesExplorerComponent],
  templateUrl: './project-details.component.html',
  styleUrl: './project-details.component.scss'
})
export class ProjectDetailsComponent implements OnInit, OnDestroy {
  project = signal<ProjectDto | null>(null);
  members = signal<ProjectMemberDto[]>([]);
  membersInfo = signal<Map<string, UserProfile>>(new Map()); 
  history = signal<ProjectHistoryDto[]>([]);
  outgoingInvites = signal<ProjectInviteDto[]>([]);
  isLoading = signal<boolean>(false);
  isDeleting = signal<boolean>(false);
  isLoadingMembers = signal<boolean>(false);
  isLoadingHistory = signal<boolean>(false);
  isLoadingInvites = signal<boolean>(false);


  historyPage = signal<number>(1);
  historyPageSize = signal<number>(10);
  historyTotal = signal<number>(0);
  historyHasMore = signal<boolean>(false);


  invitesPage = signal<number>(1);
  invitesPageSize = signal<number>(10);
  invitesTotal = signal<number>(0);
  invitesHasMore = signal<boolean>(false);
  isMembersLoaded = signal<boolean>(false); 
  isUserMember = signal<boolean>(false); 
  isUserAdmin = signal<boolean>(false); 
  projectId: string = '';
  activeTab = signal<'info' | 'files'>('info'); 


  showAddMemberForm = signal<boolean>(false);
  searchQuery = signal<string>('');
  searchResults = signal<SearchUser[]>([]);
  isSearching = signal<boolean>(false);
  selectedUser = signal<SearchUser | null>(null);
  newMemberRole = signal<ProjectMemberRole>('Contributor');
  availableRoles: ProjectMemberRole[] = ['Admin', 'Contributor', 'Reader'];
  private searchSubject = new Subject<string>();
  private destroy$ = new Subject<void>();


  participants = signal<ParticipantDto[]>([]);
  private participant: ParticipantDto | null = null;


  showNotificationModal = signal<boolean>(false);
  isSendingNotification = signal<boolean>(false);
  notificationTitle: string = '';
  notificationMessage: string = '';

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private projectService: ProjectService,
    private inviteService: InviteService,
    private signalRService: ProjectSignalRService,
    private authService: AuthService,
    private usersService: UsersService,
    private alerts: TuiAlertService,
    private collaboration: CollaborationSignalRService,
    private uploadService: UploadService
  ) {

    this.searchSubject.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      switchMap(query => {
        if (!query || query.trim().length < 2) {
          this.searchResults.set([]);
          return of([]);
        }
        this.isSearching.set(true);
        return this.usersService.searchUsers(query);
      })
    ).subscribe({
      next: (users) => {

        const memberUserIds = this.members().map(m => m.userId );
        const filteredUsers = users.filter(u => !memberUserIds.includes(u.id));
        this.searchResults.set(filteredUsers);
        this.isSearching.set(false);
      },
      error: () => {
        this.isSearching.set(false);
      }
    });
  }

  ngOnInit(): void {
    this.route.params.subscribe(params => {
      this.projectId = params['id'];
      this.loadProject();
    });
  }

  loadProject(): void {
    this.isLoading.set(true);

    this.isMembersLoaded.set(false);
    this.isUserMember.set(false);
    this.isUserAdmin.set(false);
    this.members.set([]);

    this.projectService.getProjectById(this.projectId).subscribe({
      next: (project) => {
        this.project.set(project);
        this.isLoading.set(false);

        if (project.isPublic && !this.isMember()) {
          this.activeTab.set('info');
        }

        this.loadMembers();
        this.setupSignalR();

      },
      error: (error) => {
        console.error('Error loading project:', error);
        this.alerts.open('Ошибка загрузки проекта', { label: 'Ошибка' }).subscribe();
        this.isLoading.set(false);

        this.isMembersLoaded.set(true);
        this.isUserMember.set(false);
        this.isUserAdmin.set(false);
        if (error.status === 404 || error.status === 403) {
          this.router.navigate(['/home']);
        }
      }
    });
  }

  loadMembers(): void {
    this.isLoadingMembers.set(true);

    this.projectService.getMembers(this.projectId).subscribe({
      next: (members) => {
        this.members.set(members);
        this.isMembersLoaded.set(true);
        this.isLoadingMembers.set(false);


        this.loadMembersInfo(members);


        const currentUser = this.authService.currentUser();
        const project = this.project();
        if (currentUser && project) {

          const isOwner = project.ownerId === currentUser.id;
          const isMember = isOwner || members.some(m => m.userId === currentUser.id);
          this.isUserMember.set(isMember);


          const member = members.find(m => m.userId === currentUser.id);
          const isAdmin = isOwner || member?.role === 'Admin';
          this.isUserAdmin.set(isAdmin);


          if (!isMember && project.isPublic && this.activeTab() === 'files') {
            this.activeTab.set('info');
          }


          if (isMember) {
            this.setupCollaboration();
          }
        }


        if (this.isUserMember()) {
          this.loadHistory(true);
        }
        if (this.canManageMembers()) {
          this.loadOutgoingInvites(true);
        }
      },
      error: (error) => {


        if (error.status !== 403) {
          console.error('Error loading members:', error);
          this.alerts.open('Ошибка загрузки участников', { label: 'Ошибка' }).subscribe();
        }
        this.members.set([]);
        this.isMembersLoaded.set(true);
        this.isUserMember.set(false);
        this.isUserAdmin.set(false);
        this.isLoadingMembers.set(false);


        const project = this.project();
        if (project?.isPublic && !this.isUserMember() && this.activeTab() === 'files') {
          this.activeTab.set('info');
        }
      }
    });
  }

  loadMembersInfo(members: ProjectMemberDto[]): void {
    const membersInfoMap = new Map<string, UserProfile>();
    members.forEach(member => {
      this.usersService.getUserById(member.userId).subscribe({
        next: (userInfo) => {
          membersInfoMap.set(member.userId, userInfo);
          this.membersInfo.set(new Map(membersInfoMap));
        },
        error: (err) => {
          console.error(`Error loading user info for ${member.userId}:`, err);
        }
      });
    });
  }

  getLanguageName(language: ProjectLanguage): string {
    const languages: { [key: number]: string } = {
      [ProjectLanguage.CSharp]: 'C#',
      [ProjectLanguage.NodeJS]: 'Node.js',
      [ProjectLanguage.CPlus]: 'C++',
      [ProjectLanguage.Java]: 'Java'
    };
    return languages[language] || 'Unknown';
  }

  isOwner(): boolean {
    const project = this.project();
    const currentUser = this.authService.currentUser();
    return project !== null && currentUser !== null && project.ownerId === currentUser.id;
  }

  getCurrentUserId(): string | null {
    const currentUser = this.authService.currentUser();
    return currentUser?.id || null;
  }

  isMember(): boolean {
    const project = this.project();
    const currentUser = this.authService.currentUser();
    if (!project || !currentUser) {
      return false;
    }


    if (!this.isMembersLoaded()) {
      return project.ownerId === currentUser.id;
    }


    return this.isUserMember();
  }

  canViewProject(): boolean {
    const project = this.project();
    if (!project) return false;


    if (project.isPublic) return true;


    return this.isMember();
  }

  isAdmin(): boolean {

    if (!this.isMembersLoaded()) {
      return false;
    }

    const project = this.project();
    const currentUser = this.authService.currentUser();
    if (!project || !currentUser) {
      return false;
    }


    return this.isUserAdmin();
  }

  editProject(): void {
    this.router.navigate(['/projects', this.projectId, 'edit']);
  }

  deleteProject(): void {
    if (!confirm('Вы уверены, что хотите удалить этот проект? Это действие нельзя отменить.')) {
      return;
    }

    this.isDeleting.set(true);
    this.projectService.deleteProject(this.projectId).subscribe({
      next: () => {
        this.alerts.open('Проект успешно удален', { label: 'Успех' }).subscribe();
        this.router.navigate(['/home']);
      },
      error: (error) => {
        console.error('Error deleting project:', error);
        this.alerts.open('Ошибка при удалении проекта', { label: 'Ошибка' }).subscribe();
        this.isDeleting.set(false);
      }
    });
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleString('ru-RU');
  }


  openAddMemberForm(): void {
    this.showAddMemberForm.set(true);
    this.searchQuery.set('');
    this.searchResults.set([]);
    this.selectedUser.set(null);

    this.newMemberRole.set('Contributor');
  }

  cancelAddMember(): void {
    this.showAddMemberForm.set(false);
    this.searchQuery.set('');
    this.searchResults.set([]);
    this.selectedUser.set(null);

    this.newMemberRole.set('Contributor');
  }

  onSearchChange(query: string): void {
    this.searchQuery.set(query);
    this.selectedUser.set(null);
    this.searchSubject.next(query);
  }

  selectUser(user: SearchUser): void {
    this.selectedUser.set(user);
    this.searchQuery.set(user.name);
    this.searchResults.set([]);
  }

  clearSelection(): void {
    this.selectedUser.set(null);
    this.searchQuery.set('');
    this.searchResults.set([]);
  }

  addMember(): void {
    const selectedUser = this.selectedUser();
    if (!selectedUser) {
      this.alerts.open('Выберите пользователя из результатов поиска', { label: 'Ошибка' }).subscribe();
      return;
    }


    const isAlreadyMember = this.members().some(m => m.userId === selectedUser.id);
    if (isAlreadyMember) {
      this.alerts.open('Этот пользователь уже является участником проекта', { label: 'Ошибка' }).subscribe();
      return;
    }


    this.inviteService.inviteToProject(this.projectId, {
      inviteeId: selectedUser.id
    }).subscribe({
      next: () => {
        this.alerts.open('Приглашение отправлено', { label: 'Успех' }).subscribe();
        this.loadMembers();
        this.loadOutgoingInvites(true); 
        this.cancelAddMember();
      },
      error: (error: any) => {
        console.error('Error sending invite:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при отправке приглашения',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  getInitials(name: string): string {
    if (!name) return '?';
    return name
      .split(' ')
      .map(n => n[0])
      .join('')
      .toUpperCase()
      .slice(0, 2);
  }

  removeMember(userId: string): void {
    if (!confirm('Вы уверены, что хотите удалить этого участника?')) {
      return;
    }

    this.projectService.removeMember(this.projectId, userId).subscribe({
      next: () => {
        this.alerts.open('Участник успешно удален', { label: 'Успех' }).subscribe();
        this.loadMembers();
      },
      error: (error) => {
        console.error('Error removing member:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при удалении участника',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  leaveProject(): void {
    if (!confirm('Вы уверены, что хотите покинуть этот проект?')) {
      return;
    }

    this.projectService.leaveProject(this.projectId).subscribe({
      next: () => {
        this.alerts.open('Вы покинули проект', { label: 'Успех' }).subscribe();

        this.router.navigate(['/home']);
      },
      error: (error) => {
        console.error('Error leaving project:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при выходе из проекта',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  changeMemberRole(member: ProjectMemberDto, newRole: ProjectMemberRole): void {
    if (member.role === newRole) {
      return;
    }

    this.projectService.updateMemberRole(this.projectId, member.userId, {
      newRole
    }).subscribe({
      next: () => {
        this.alerts.open('Роль участника успешно изменена', { label: 'Успех' }).subscribe();

          this.loadMembers();
          if (this.isMember()) {
            this.loadHistory(true);
          }
      },
      error: (error) => {
        console.error('Error updating member role:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при изменении роли',
          { label: 'Ошибка' }
        ).subscribe();

        this.loadMembers();
      }
    });
  }

  getRoleName(role: ProjectMemberRole): string {
    const roleNames: { [key in ProjectMemberRole]: string } = {
      'Admin': 'Администратор',
      'Contributor': 'Участник',
      'Reader': 'Читатель'
    };
    return roleNames[role] || role;
  }

  getPermissionNames(permissions: number): string[] {
    return getPermissionNames(permissions);
  }

  canManageMembers(): boolean {

    if (!this.isMembersLoaded()) {
      return false;
    }


    return this.isOwner() || this.isAdmin();
  }


  loadHistory(reset: boolean = false): void {
    if (reset) {
      this.historyPage.set(1);
      this.history.set([]);
    }

    this.isLoadingHistory.set(true);
    const limit = this.historyPageSize() * this.historyPage();
    this.projectService.getProjectHistory(this.projectId, limit).subscribe({
      next: (history) => {

        this.history.set(history);
        this.historyTotal.set(history.length);

        this.historyHasMore.set(history.length >= limit && history.length > 0);
        this.isLoadingHistory.set(false);
      },
      error: (error) => {
        console.error('Error loading history:', error);
        this.isLoadingHistory.set(false);
      }
    });
  }

  loadMoreHistory(): void {
    if (this.hasMoreHistory() && !this.isLoadingHistory()) {
      this.historyPage.update(page => page + 1);
    }
  }

  resetHistory(): void {
    this.loadHistory(true);
  }

  getHistoryActionName(action: number): string {
    return getActionName(action);
  }

  parseHistoryDetails(details?: string): any {
    if (!details) return null;
    try {
      return JSON.parse(details);
    } catch {
      return null;
    }
  }


  loadOutgoingInvites(reset: boolean = false): void {
    if (reset) {
      this.invitesPage.set(1);
      this.outgoingInvites.set([]);
    }

    this.isLoadingInvites.set(true);
    this.inviteService.getOutgoingInvites(this.projectId).subscribe({
      next: (invites: ProjectInviteDto[]) => {

        this.outgoingInvites.set(invites);
        this.invitesTotal.set(invites.length);

        const pageSize = this.invitesPageSize();
        const currentPage = this.invitesPage();
        this.invitesHasMore.set(invites.length > currentPage * pageSize);
        this.isLoadingInvites.set(false);
      },
      error: (error: any) => {
        console.error('Error loading invites:', error);
        this.isLoadingInvites.set(false);
      }
    });
  }

  loadMoreInvites(): void {
    if (this.hasMoreInvites() && !this.isLoadingInvites()) {
      this.invitesPage.update(page => page + 1);
    }
  }

  resetInvites(): void {
    this.invitesPage.set(1);
    this.loadOutgoingInvites(true);
  }



  cancelInviteById(inviteId: string): void {
    if (!confirm('Вы уверены, что хотите отменить это приглашение?')) {
      return;
    }

    this.inviteService.cancelInvite(inviteId).subscribe({
      next: () => {
        this.alerts.open('Приглашение отменено', { label: 'Успех' }).subscribe();
        this.loadOutgoingInvites(true);
      },
      error: (error: any) => {
        console.error('Error canceling invite:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при отмене приглашения',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  getInviteStatusName(status: number): string {
    const statusNames: { [key: number]: string } = {
      1: 'Отправлено',
      2: 'Принято',
      3: 'Отклонено'
    };
    return statusNames[status] || 'Неизвестно';
  }

  getPaginatedInvites(): ProjectInviteDto[] {
    const invites = this.outgoingInvites();
    const pageSize = this.invitesPageSize();
    const currentPage = this.invitesPage();
    const startIndex = 0;
    const endIndex = currentPage * pageSize;
    return invites.slice(startIndex, endIndex);
  }

  hasMoreInvites(): boolean {
    const invites = this.outgoingInvites();
    const pageSize = this.invitesPageSize();
    const currentPage = this.invitesPage();
    return invites.length > currentPage * pageSize;
  }

  getPaginatedHistory(): ProjectHistoryDto[] {
    const history = this.history();
    const pageSize = this.historyPageSize();
    const currentPage = this.historyPage();
    const startIndex = 0;
    const endIndex = currentPage * pageSize;
    return history.slice(startIndex, endIndex);
  }

  hasMoreHistory(): boolean {
    const history = this.history();
    const pageSize = this.historyPageSize();
    const currentPage = this.historyPage();
    return history.length > currentPage * pageSize;
  }


  async setupSignalR(): Promise<void> {
    try {
      await this.signalRService.connect();
      await this.signalRService.joinProject(this.projectId);
      console.log('SignalR connected and joined project:', this.projectId);
    } catch (error) {
      console.error('Error setting up SignalR:', error);
    }


    this.signalRService.projectUpdated$
      .pipe(takeUntil(this.destroy$))
      .subscribe((event: ProjectUpdatedEvent) => {
        if (event.projectId === this.projectId) {
          console.log('Project updated event received:', event);
          this.loadProject();
          this.alerts.open('Проект был обновлен', { label: 'Обновление' }).subscribe();
        }
      });

    this.signalRService.memberAdded$
      .pipe(takeUntil(this.destroy$))
      .subscribe((event: ProjectMemberAddedEvent) => {
        if (event.projectId === this.projectId) {
          console.log('Member added event received:', event);

          this.loadMembers();
          if (this.isMember()) {
            this.loadHistory(true);
          }
        }
      });

    this.signalRService.memberRemoved$
      .pipe(takeUntil(this.destroy$))
      .subscribe((event: ProjectMemberRemovedEvent) => {
        if (event.projectId === this.projectId) {
          console.log('Member removed event received:', event);

          this.loadMembers();
          if (this.isMember()) {
            this.loadHistory(true);
          }
        }
      });

    this.signalRService.memberRoleChanged$
      .pipe(takeUntil(this.destroy$))
      .subscribe((event: ProjectMemberRoleChangedEvent) => {

        const eventProjectId = String(event.projectId).toLowerCase();
        const currentProjectId = String(this.projectId).toLowerCase();

        if (eventProjectId === currentProjectId) {
          console.log('Member role changed event received:', event);
          console.log('Event projectId:', eventProjectId, 'Current projectId:', currentProjectId);


          this.loadMembers();
          if (this.isMember()) {
            this.loadHistory(true);
          }


          const currentUser = this.authService.currentUser();
          if (currentUser && String(event.userId).toLowerCase() === String(currentUser.id).toLowerCase()) {
            this.alerts.open(`Ваша роль изменена на: ${this.getRoleName(event.newRole as ProjectMemberRole)}`, { 
              label: 'Роль изменена' 
            }).subscribe();
          }
        } else {
          console.log('Member role changed event ignored - projectId mismatch:', {
            eventProjectId,
            currentProjectId
          });
        }
      });

    this.signalRService.inviteStatusChanged$
      .pipe(takeUntil(this.destroy$))
      .subscribe((event: InviteStatusChangedEvent) => {
        const eventProjectId = String(event.projectId).toLowerCase();
        const currentProjectId = String(this.projectId).toLowerCase();

        if (eventProjectId === currentProjectId) {
          console.log('Invite status changed event received:', event);

          this.loadOutgoingInvites(true);

          if (this.isMember()) {
            this.loadHistory(true);
          }
        }
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    this.signalRService.leaveProject(this.projectId);
    if (this.participant) {
      this.collaboration.disconnect();
    }
  }

  private setupCollaboration(): void {
    if (!this.projectId) return;

    const user = this.authService.currentUser();
    if (!user) {
      return;
    }

    this.participant = {
      userId: user.id,
      name: user.name,
      avatarUrl: user.photoPath || '',
      color: this.pickColor(user.id)
    };

    this.collaboration.connect(this.projectId, this.participant);










  }

  pickColor(seed: string): string {
    const palette = ['#F87171', '#60A5FA', '#34D399', '#FBBF24', '#A78BFA', '#F472B6', '#38BDF8', '#FB7185', '#22D3EE', '#C084FC'];
    let hash = 0;
    for (let i = 0; i < seed.length; i++) {
      hash = seed.charCodeAt(i) + ((hash << 5) - hash);
    }
    const index = Math.abs(hash) % palette.length;
    return palette[index];
  }

  getMemberAvatarUrl(userId: string): string {
    const info = this.membersInfo().get(userId);
    return this.uploadService.getAvatarUrl(info?.photoPath);
  }

  getMemberDisplayName(userId: string): string {
    return this.membersInfo().get(userId)?.name || userId;
  }

  getAvatarUrl(photoPath: string | null | undefined): string {
    return this.uploadService.getAvatarUrl(photoPath);
  }


  openNotificationModal(): void {
    this.notificationTitle = '';
    this.notificationMessage = '';
    this.showNotificationModal.set(true);
  }

  closeNotificationModal(): void {
    this.showNotificationModal.set(false);
  }

  sendNotification(): void {
    if (!this.notificationTitle.trim() || !this.notificationMessage.trim()) {
      return;
    }

    this.isSendingNotification.set(true);
    this.projectService.sendNotificationToMembers(
      this.projectId,
      this.notificationTitle.trim(),
      this.notificationMessage.trim()
    ).subscribe({
      next: () => {
        this.alerts.open('Уведомление отправлено всем участникам проекта', { label: 'Успешно' }).subscribe();
        this.closeNotificationModal();
        this.isSendingNotification.set(false);
      },
      error: (error) => {
        console.error('Error sending notification:', error);
        this.alerts.open(error.error?.message || 'Ошибка при отправке уведомления', { label: 'Ошибка' }).subscribe();
        this.isSendingNotification.set(false);
      }
    });
  }
}

