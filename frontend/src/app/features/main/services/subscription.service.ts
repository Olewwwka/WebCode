import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

export interface SubscriptionInfo {
  tier: string;
  tierLevel: number;
  subscription: {
    id: string;
    tier: string;
    status: string;
    startDate: string;
    endDate: string;
  } | null;
}

export interface CheckoutSession {
  sessionId: string;
  url: string;
}

export interface PortalSession {
  url: string;
}

@Injectable({
  providedIn: 'root'
})
export class SubscriptionService {
  private readonly apiUrl = 'http://localhost:5000/api';
  
  
  currentTierLevel = signal<number>(0);
  currentTier = signal<string>('Bronze');
  private loaded = false;

  constructor(private http: HttpClient) {
    this.loadSubscription();
  }

  private loadSubscription(): void {
    if (this.loaded) return;
    this.getMySubscription().subscribe({
      next: () => { this.loaded = true; },
      error: () => { this.loaded = true; }
    });
  }

  getMySubscription(): Observable<SubscriptionInfo> {
    return this.http.get<SubscriptionInfo>(`${this.apiUrl}/subscriptions/me`).pipe(
      tap(info => {
        this.currentTierLevel.set(info.tierLevel);
        this.currentTier.set(info.tier);
      })
    );
  }

  getUserTier(userId: string): Observable<{ userId: string; tier: string; tierLevel: number }> {
    return this.http.get<{ userId: string; tier: string; tierLevel: number }>(
      `${this.apiUrl}/subscriptions/users/${userId}/tier`
    );
  }

  checkTierAccess(userId: string, tier: 'Bronze' | 'Silver' | 'Gold'): Observable<{ hasAccess: boolean }> {
    return this.http.get<{ hasAccess: boolean }>(
      `${this.apiUrl}/subscriptions/users/${userId}/access/${tier}`
    );
  }

  createCheckoutSession(tier: 'Silver' | 'Gold', successUrl: string, cancelUrl: string): Observable<CheckoutSession> {
    const tierValue = tier === 'Silver' ? 1 : 2;
    return this.http.post<CheckoutSession>(`${this.apiUrl}/subscriptions/checkout`, {
      tier: tierValue,
      successUrl,
      cancelUrl
    });
  }

  createPortalSession(returnUrl: string): Observable<PortalSession> {
    return this.http.post<PortalSession>(`${this.apiUrl}/subscriptions/portal`, {
      returnUrl
    });
  }

  hasTierAccess(requiredTierLevel: number): boolean {
    return this.currentTierLevel() >= requiredTierLevel;
  }
}
