import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { debounceTime, distinctUntilChanged, switchMap } from 'rxjs/operators';
import { Subject, of } from 'rxjs';
import { UsersService } from '../../services/users.service';
import { UploadService } from '../../services/upload.service';
import { SearchUser, FriendStatus } from '../models/search-user';
import { TuiAlertService } from '@taiga-ui/core';
import { AuthService } from '../../../features/auth/services/auth.service';
import { FriendsSignalRService } from '../../services/friends-signalr.service';

@Component({
  selector: 'app-user-search',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './user-search.component.html',
  styleUrl: './user-search.component.scss'
})
export class UserSearchComponent {
  searchTerm = signal('');
  searchResults = signal<SearchUser[]>([]);
  isLoading = signal(false);
  /** Битая ссылка на аватар — показываем инициалы */
  avatarFailedIds = signal<Set<string>>(new Set());
  private searchSubject = new Subject<string>();

  constructor(
    private usersService: UsersService,
    private alerts: TuiAlertService,
    private uploadService: UploadService,
    private authService: AuthService,
    private friendsSignalRService: FriendsSignalRService
  ) {

    this.searchSubject.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      switchMap(query => {
        if (!query || query.trim().length < 2) {
          this.searchResults.set([]);
          return of([]);
        }
        this.isLoading.set(true);
        return this.usersService.searchUsers(query);
      })
    ).subscribe({
      next: (users) => {
        const currentUserId = this.authService.currentUser()?.id;
        this.searchResults.set(users.filter(user => user.id !== currentUserId));
        this.avatarFailedIds.set(new Set());
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  onSearchChange(value: string): void {
    this.searchTerm.set(value);
    this.searchSubject.next(value);
  }

  sendFriendRequest(user: SearchUser): void {
    this.usersService.sendFriendRequest(user.id).subscribe({
      next: () => {
        this.alerts.open('Запрос на добавление отправлен', { label: 'Успех' }).subscribe();

        this.friendsSignalRService.notifyOutgoingRequestCreated(user.id);
        this.searchResults.update(results => 
          results.map(u => 
            u.id === user.id 
              ? { ...u, friendStatus: FriendStatus.Pending }
              : u
          )
        );
      },
      error: (error: any) => {
        if (error.status === 409) {
          this.alerts.open(
            'Запрос уже существует или вы уже связаны с этим пользователем',
            { label: 'Конфликт' }
          ).subscribe();
        } else {
          this.alerts.open(
            error.error?.message || 'Ошибка при отправке запроса',
            { label: 'Ошибка' }
          ).subscribe();
        }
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

  getAvatarUrl(photoPath: string | null | undefined): string {
    return this.uploadService.getAvatarUrl(photoPath);
  }

  onAvatarError(userId: string): void {
    this.avatarFailedIds.update(s => new Set(s).add(userId));
  }

  showAvatarImage(user: SearchUser): boolean {
    const p = user.photoPath?.trim();
    if (!p) return false;
    return !this.avatarFailedIds().has(user.id);
  }

  getFriendStatusText(status: FriendStatus): string {
    switch (status) {
      case FriendStatus.None:
        return '';
      case FriendStatus.Friend:
        return 'Друг';
      case FriendStatus.Pending:
        return 'Ожидает';
      case FriendStatus.Rejected:
        return 'Отклонен';
      default:
        return '';
    }
  }

  canAddFriend(user: SearchUser): boolean {
    return user.friendStatus === FriendStatus.None;
  }
}
