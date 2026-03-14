import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../../features/auth/services/auth.service';
import { UsersService } from '../../services/users.service';
import { UsersSideBarBarModel } from '../models/users-sidebar.model';
import { PresenceService } from '../../../core/services/presence.service';
import { TuiAlertService } from '@taiga-ui/core';
import { UploadService } from '../../services/upload.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss'
})
export class ProfileComponent implements OnInit {
  private authService = inject(AuthService);
  private usersService = inject(UsersService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private presenceService = inject(PresenceService);
  private alerts = inject(TuiAlertService);
  private uploadService = inject(UploadService);
  
  currentUser = this.authService.currentUser;
  profileUser = signal<UsersSideBarBarModel | null>(null);
  isLoading = signal(false);
  isOwnProfile = signal(true);
  errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      const userId = params.get('id');
      const currentUserId = this.currentUser()?.id;
      
      if (userId) {
        // Если пытаемся открыть свой профиль через /profile/:id, перенаправляем на /profile
        if (userId === currentUserId) {
          this.router.navigate(['/profile']);
          return;
        }
        
        this.isOwnProfile.set(false);
        this.loadUserProfile(userId);
      } else {
        this.isOwnProfile.set(true);
        this.profileUser.set(null);
        this.errorMessage.set(null);
      }
    });
  }

  loadUserProfile(userId: string): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    
    this.usersService.getUserById(userId).subscribe({
      next: (user) => {
        this.profileUser.set({
          ...user,
          isOnline: this.presenceService.isUserOnline(user.id)
        });
        this.isLoading.set(false);
      },
      error: (error: any) => {
        console.error('Error loading user profile:', error);
        this.isLoading.set(false);
        
        const errorMsg = error.error?.message || error.message || 'Не удалось загрузить профиль пользователя';
        this.errorMessage.set(errorMsg);
        
        this.alerts.open(
          errorMsg,
          { label: 'Ошибка'}
        ).subscribe();
        
        setTimeout(() => {
          this.router.navigate(['/home']);
        }, 2000);
      }
    });
  }

  getDisplayUser(): UsersSideBarBarModel | null {
    if (this.isOwnProfile()) {
      const user = this.currentUser();
      if (!user) return null;
      const photoPath = user.photoPath && user.photoPath.trim() !== '' ? user.photoPath : undefined;
      console.log('getDisplayUser - own profile:', { user, photoPath });
      return {
        id: user.id,
        name: user.name,
        photoPath: photoPath,
        isOnline: this.presenceService.isUserOnline(user.id),
        lastOnline: '',
        friendStatus: 0 as any
      };
    }
    const profileUser = this.profileUser();
    if (!profileUser) return null;
    const photoPath = profileUser.photoPath && profileUser.photoPath.trim() !== '' ? profileUser.photoPath : undefined;
    console.log('getDisplayUser - other profile:', { profileUser, photoPath });
    return {
      ...profileUser,
      photoPath: photoPath
    };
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

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files[0]) {
      const file = input.files[0];
      this.uploadAvatar(file);
    }
  }

  uploadAvatar(file: File): void {
    this.isLoading.set(true);
    this.uploadService.uploadAvatar(file).subscribe({
      next: (response) => {
        console.log('Avatar uploaded, response:', response);
        if (this.isOwnProfile()) {
          // Обновляем данные пользователя
          this.authService.getCurrentUser().subscribe({
            next: (user) => {
              console.log('User updated after avatar upload:', user);
              this.isLoading.set(false);
              this.alerts.open('Аватар успешно загружен', { label: 'Успех' }).subscribe();
            },
            error: (error) => {
              console.error('Error updating user:', error);
              this.isLoading.set(false);
              this.alerts.open('Аватар загружен, но не удалось обновить данные', { label: 'Предупреждение' }).subscribe();
            }
          });
        } else {
          this.isLoading.set(false);
          this.alerts.open('Аватар успешно загружен', { label: 'Успех' }).subscribe();
        }
      },
      error: (error: any) => {
        console.error('Error uploading avatar:', error);
        this.isLoading.set(false);
        this.alerts.open(
          error.error?.message || 'Ошибка при загрузке аватара',
          { label: 'Ошибка' }
        ).subscribe();
      }
    });
  }

  getAvatarUrl(photoPath: string | null | undefined): string {
    if (!photoPath || photoPath.trim() === '') {
      console.log('getAvatarUrl: empty photoPath');
      return '';
    }
    if (photoPath.startsWith('http')) {
      console.log('getAvatarUrl: full URL', photoPath);
      return photoPath;
    }
    const url = `http://localhost:5067${photoPath}`;
    console.log('getAvatarUrl: constructed URL', url);
    return url;
  }

  onImageError(event: Event): void {
    const img = event.target as HTMLImageElement;
    console.error('Image load error:', {
      src: img.src,
      photoPath: this.getDisplayUser()?.photoPath,
      error: event
    });
    // Не скрываем изображение, чтобы видеть проблему
  }

  onImageLoad(event: Event): void {
    console.log('Image loaded successfully:', (event.target as HTMLImageElement).src);
  }
}