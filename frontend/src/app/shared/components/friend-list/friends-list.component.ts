import { Component, signal, OnInit, effect, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { UsersService } from '../../services/users.service';
import { UsersSideBarBarModel } from '../models/users-sidebar.model';
import { UserSearchComponent } from '../user-search/user-search.component';
import { TuiAlertService } from '@taiga-ui/core';
import { PresenceService } from '../../../core/services/presence.service';
import { FriendsSignalRService } from '../../services/friends-signalr.service';
import { UploadService } from '../../services/upload.service';

type TabType = 'friends' | 'incoming' | 'outgoing';

@Component({
  selector: 'app-friends-list',
  standalone: true,
  imports: [CommonModule, UserSearchComponent],
  templateUrl: './friends-list.component.html',
  styleUrl: './friends-list.component.scss'
})
export class FriendsListComponent implements OnInit, OnDestroy {
  activeTab = signal<TabType>('friends');
  friends = signal<UsersSideBarBarModel[]>([]);
  incomingRequests = signal<UsersSideBarBarModel[]>([]);
  outgoingRequests = signal<UsersSideBarBarModel[]>([]);
  isLoading = signal(false);

  constructor(
    private uploadService: UploadService,
    private usersService: UsersService,
    private alerts: TuiAlertService,
    private presenceService: PresenceService,
    private router: Router,
    private friendsHub: FriendsSignalRService
  ) {
    effect(() => {
      const tab = this.activeTab();
      if (tab) {
        this.loadTabData(tab);
      }
    });

    effect(() => {
      const onlineUsers = this.presenceService.onlineUsers();
      this.updateOnlineStatuses();
    });
  }

  ngOnInit(): void {
    this.loadTabData('friends');
    
    this.friendsHub.connect();
    this.friendsHub.requestReceived$.subscribe(() => {
      this.loadTabData('incoming');
    });
    this.friendsHub.requestAccepted$.subscribe(() => {
      this.loadTabData('friends');
      this.loadTabData('incoming');
      this.loadTabData('outgoing');
    });
    this.friendsHub.requestDeclined$.subscribe(() => {
      this.loadTabData('outgoing');
      this.loadTabData('incoming');
    });
    this.friendsHub.friendRemoved$.subscribe(() => {
      this.loadTabData('friends');
    });
    this.friendsHub.outgoingRequestCreated$.subscribe(() => {
      this.loadTabData('outgoing');
    });
  }

  ngOnDestroy(): void {
    
  }

  updateOnlineStatuses(): void {
    this.friends.update(friends => 
      friends.map(f => ({
        ...f,
        isOnline: this.presenceService.isUserOnline(f.id)
      }))
    );
    this.incomingRequests.update(requests => 
      requests.map(r => ({
        ...r,
        isOnline: this.presenceService.isUserOnline(r.id)
      }))
    );
    this.outgoingRequests.update(requests => 
      requests.map(r => ({
        ...r,
        isOnline: this.presenceService.isUserOnline(r.id)
      }))
    );
  }

  loadTabData(tab: TabType): void {
    this.isLoading.set(true);
    
    switch (tab) {
      case 'friends':
        this.usersService.getAllFriends().subscribe({
          next: (friends) => {
            this.friends.set(friends.map(f => ({
              ...f,
              isOnline: this.presenceService.isUserOnline(f.id)
            })));
            this.isLoading.set(false);
          },
          error: () => this.isLoading.set(false)
        });
        break;
      case 'incoming':
        this.usersService.getIncomingRequests().subscribe({
          next: (requests) => {
            this.incomingRequests.set(requests.map(r => ({
              ...r,
              isOnline: this.presenceService.isUserOnline(r.id)
            })));
            this.isLoading.set(false);
          },
          error: () => this.isLoading.set(false)
        });
        break;
      case 'outgoing':
        this.usersService.getOutgoingRequests().subscribe({
          next: (requests) => {
            this.outgoingRequests.set(requests.map(r => ({
              ...r,
              isOnline: this.presenceService.isUserOnline(r.id)
            })));
            this.isLoading.set(false);
          },
          error: () => this.isLoading.set(false)
        });
        break;
    }
  }

  setActiveTab(tab: TabType): void {
    this.activeTab.set(tab);
  }

  acceptFriendRequest(friendId: string): void {
    this.usersService.acceptFriendRequest(friendId).subscribe({
      next: () => {
        this.alerts.open('Запрос принят', { label: 'Успех' }).subscribe();
        this.loadTabData('incoming');
        this.loadTabData('friends');
      },
      error: (error: any) => {
        this.alerts.open(
          error.error?.message || 'Ошибка при принятии запроса',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  declineFriendRequest(friendId: string): void {
    this.usersService.declineFriendRequest(friendId).subscribe({
      next: () => {
        this.alerts.open('Запрос отклонен', { label: 'Успех' }).subscribe();
        this.loadTabData('incoming');
      },
      error: (error: any) => {
        this.alerts.open(
          error.error?.message || 'Ошибка при отклонении запроса',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  cancelOutgoingRequest(friendId: string): void {
    this.usersService.removeFriend(friendId).subscribe({
      next: () => {
        this.alerts.open('Запрос отменен', { label: 'Успех' }).subscribe();
        this.loadTabData('outgoing');
      },
      error: (error: any) => {
        this.alerts.open(
          error.error?.message || 'Ошибка при отмене запроса',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  removeFriend(friendId: string): void {
    this.usersService.removeFriend(friendId).subscribe({
      next: () => {
        this.alerts.open('Друг удален', { label: 'Успех' }).subscribe();
        this.loadTabData('friends');
      },
      error: (error: any) => {
        this.alerts.open(
          error.error?.message || 'Ошибка при удалении друга',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  openUserProfile(userId: string, event?: Event): void {
    if (event) {
      event.stopPropagation();
    }
    this.router.navigate(['/profile', userId]);
  }

  openChat(userId: string): void {
    this.router.navigate(['/chats'], {
      queryParams: { userId }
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

  getCurrentList(): UsersSideBarBarModel[] {
    switch (this.activeTab()) {
      case 'friends':
        return this.friends();
      case 'incoming':
        return this.incomingRequests();
      case 'outgoing':
        return this.outgoingRequests();
      default:
        return [];
    }
  }

    getAvatarUrl(photoPath: string | null | undefined): string {
        return this.uploadService.getAvatarUrl(photoPath);
    }
}
