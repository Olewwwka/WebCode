import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../../features/auth/services/auth.service';
import { UsersService } from '../../services/users.service';
import { PresenceService } from '../../../core/services/presence.service';
import { TuiAlertService } from '@taiga-ui/core';
import { UploadService } from '../../services/upload.service';
import { UserProfile } from '../models/user-profile.model';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { SubscriptionService, SubscriptionInfo } from '../../../features/main/services/subscription.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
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
  private fb = inject(FormBuilder);
  private subscriptionService = inject(SubscriptionService);
  
  currentUser = this.authService.currentUser;
  profileUser = signal<UserProfile | null>(null);
  isLoading = signal(false);
  isOwnProfile = signal(true);
  errorMessage = signal<string | null>(null);
  subscriptionInfo = signal<SubscriptionInfo | null>(null);
  isLoadingSubscription = signal(false);
  profileForm: FormGroup = this.fb.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    telegramId: ['']
  });

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      const userId = params.get('id');
      const currentUserId = this.currentUser()?.id;
      
      if (userId) {
        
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
        this.patchFormFromCurrent();
        this.loadSubscription();
      }
    });
    
    
    this.route.queryParamMap.subscribe(params => {
      const subscriptionStatus = params.get('subscription');
      if (subscriptionStatus === 'success') {
        this.loadSubscription();
        this.alerts.open('Подписка успешно оформлена!', { label: 'Успех' }).subscribe();
      }
    });
  }

  loadSubscription(): void {
    if (!this.isOwnProfile()) return;
    this.isLoadingSubscription.set(true);
    this.subscriptionService.getMySubscription().subscribe({
      next: (info) => {
        this.subscriptionInfo.set(info);
        this.isLoadingSubscription.set(false);
      },
      error: () => {
        this.isLoadingSubscription.set(false);
      }
    });
  }

  private patchFormFromCurrent(): void {
    const user = this.currentUser();
    if (!user) return;
    this.profileForm.patchValue({
      name: user.name,
      email: user.email,
      telegramId: user.telegramId ?? ''
    });
    this.profileForm.enable();
  }

  loadUserProfile(userId: string): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    
    this.usersService.getUserById(userId).subscribe({
      next: (user) => {
        this.profileUser.set({
          ...user,
          isOnline: this.presenceService.isUserOnline(user.id) || user.isOnline
        });
        this.profileForm.patchValue({
          name: user.name,
          email: user.email,
          telegramId: user.telegramId ?? ''
        });
        this.profileForm.disable(); 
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

  getDisplayUser(): UserProfile | null {
    if (this.isOwnProfile()) {
      const user = this.currentUser();
      if (!user) return null;
      const photoPath = user.photoPath && user.photoPath.trim() !== '' ? user.photoPath : undefined;
      return {
        id: user.id,
        name: user.name,
        email: user.email,
        role: user.role,
        telegramId: user.telegramId,
        photoPath: photoPath,
        isOnline: this.presenceService.isUserOnline(user.id) || user.isOnline || true,
        lastOnline: '',
      };
    }
    const profileUser = this.profileUser();
    if (!profileUser) return null;
    const photoPath = profileUser.photoPath && profileUser.photoPath.trim() !== '' ? profileUser.photoPath : undefined;
    return {
      ...profileUser,
      photoPath: photoPath
    };
  }

  getRoleLabel(role: string): string {
    if (!role) return 'Пользователь';
    return role.toLowerCase() === 'admin' ? 'Админ' : 'Пользователь';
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
        if (this.isOwnProfile()) {
          
          this.authService.getCurrentUser().subscribe({
            next: (user) => {
              this.isLoading.set(false);
              this.alerts.open('Аватар успешно загружен', { label: 'Успех' }).subscribe();
              this.patchFormFromCurrent();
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
      return '';
    }
    if (photoPath.startsWith('http')) {
      return photoPath;
    }
    const url = `http://localhost:5000${photoPath}`;
    return url;
  }

  onImageError(event: Event): void {
    const img = event.target as HTMLImageElement;
  }

  saveProfile(): void {
    if (!this.isOwnProfile()) return;
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }
    const payload = {
      name: this.profileForm.value.name,
      email: this.profileForm.value.email,
      telegramId: this.profileForm.value.telegramId
    };
    this.isLoading.set(true);
    this.usersService.updateMe(payload).subscribe({
      next: () => {
        this.authService.getCurrentUser().subscribe({
          next: () => {
            this.isLoading.set(false);
            this.alerts.open('Профиль обновлён', { label: 'Успех' }).subscribe();
          },
          error: () => {
            this.isLoading.set(false);
            this.alerts.open('Обновлено, но не удалось обновить данные пользователя', { label: 'Предупреждение' }).subscribe();
          }
        });
      },
      error: (error: any) => {
        this.isLoading.set(false);
        this.alerts.open(error.error?.message || 'Ошибка при обновлении профиля', { label: 'Ошибка' }).subscribe();
      }
    });
  }

  getTierClass(): string {
    return this.subscriptionInfo()?.tier?.toLowerCase() || 'bronze';
  }

  getSubscriptionStatusLabel(): string {
    const status = this.subscriptionInfo()?.subscription?.status;
    if (!status) return 'Бесплатный';
    const labels: Record<string, string> = {
      'Active': 'Активна',
      'PastDue': 'Просрочена',
      'Canceled': 'Отменена',
      'Pending': 'Ожидает оплаты'
    };
    return labels[status] || status;
  }

  formatDate(dateStr: string | undefined): string {
    if (!dateStr) return '—';
    return new Date(dateStr).toLocaleDateString('ru-RU');
  }

  buySubscription(tier: 'Silver' | 'Gold'): void {
    const successUrl = window.location.origin + '/profile?subscription=success';
    const cancelUrl = window.location.origin + '/profile?subscription=cancel';
    
    this.isLoadingSubscription.set(true);
    this.subscriptionService.createCheckoutSession(tier, successUrl, cancelUrl).subscribe({
      next: (session) => {
        window.location.href = session.url;
      },
      error: (err) => {
        this.isLoadingSubscription.set(false);
        this.alerts.open(err.error?.message || 'Ошибка при создании сессии оплаты', { label: 'Ошибка' }).subscribe();
      }
    });
  }

  manageSubscription(): void {
    const returnUrl = window.location.origin + '/profile';
    this.isLoadingSubscription.set(true);
    this.subscriptionService.createPortalSession(returnUrl).subscribe({
      next: (session) => {
        window.location.href = session.url;
      },
      error: (err) => {
        this.isLoadingSubscription.set(false);
        this.alerts.open(err.error?.message || 'Ошибка при открытии портала', { label: 'Ошибка' }).subscribe();
      }
    });
  }
}