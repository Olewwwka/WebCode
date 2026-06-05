import { Component, inject, OnInit, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../../features/auth/services/auth.service';
import { NotificationsComponent } from '../../../features/main/components/notifications/notifications.component';
import { UploadService } from '../../services/upload.service';
import { SubscriptionService } from '../../../features/main/services/subscription.service';
import { ThemeService } from '../../../core/services/theme.service';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, NotificationsComponent],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss'
})
export class HeaderComponent implements OnInit {
  private authService = inject(AuthService);
  private uploadService = inject(UploadService);
  private subscriptionService = inject(SubscriptionService);
  private themeService = inject(ThemeService);
  
  currentUser = this.authService.currentUser;
  isAuthenticated = this.authService.isAuthenticated;
  currentTier = this.subscriptionService.currentTier;
  currentTheme = this.themeService.currentTheme;
  
  isAdmin = computed(() => this.currentUser()?.role === 'Admin');

  ngOnInit(): void {
    if (this.isAuthenticated()) {
      this.subscriptionService.getMySubscription().subscribe();
    }
  }

  getAvatarUrl(): string {
    return this.uploadService.getAvatarUrl(this.currentUser()?.photoPath);
  }

  logout(): void {
    this.authService.logout();
  }

  toggleTheme(): void {
    this.themeService.toggleTheme();
  }

  getInitials(): string {
    const user = this.currentUser();
    if (!user || !user.name) return '?';
    return user.name
      .split(' ')
      .map(n => n[0])
      .join('')
      .toUpperCase()
      .slice(0, 2);
  }

  getTierClass(): string {
    const tier = this.currentTier();
    return tier.toLowerCase();
  }

  showTierBadge(): boolean {
    return true; 
  }
}
