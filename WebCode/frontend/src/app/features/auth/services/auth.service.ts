import { Injectable, signal, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap, catchError, of } from 'rxjs';
import { Router } from '@angular/router';
import { LoginRequest } from '../models/login.request';
import { RegisterRequest } from '../models/register.request';
import { AuthResponse } from '../models/auth.response';
import { User } from '../models/user';
import { PresenceService } from '../../../core/services/presence.service';

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly API_URL = 'http://localhost:5067/api/auth';
  private readonly ACCESS_TOKEN_KEY = 'access_token';
  private readonly REFRESH_TOKEN_KEY = 'refresh_token';
  private readonly USER_KEY = 'user';

  currentUser = signal<User | null>(null);
  isAuthenticated = signal<boolean>(false);
  private presenceService = inject(PresenceService);

  constructor(
    private http: HttpClient,
    private router: Router
  ) {
    this.loadUserFromStorage();
  }

  login(credentials: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.API_URL}/login`, credentials).pipe(
      tap((response) => {
        this.setAuthData(response);
        this.loadCurrentUser();
        this.presenceService.createHubConnection();
      }),
      catchError((error) => {
        console.error('Login error:', error);
        return of(error);
      })
    );
  }
  
  register(userData: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.API_URL}/register`, userData).pipe(
      tap((response) => {
        this.setAuthData(response);
        this.loadCurrentUser();
        this.presenceService.createHubConnection();
      }),
      catchError((error) => {
        console.error('Register error:', error);
        return of(error);
      })
    );
  }
  
  getCurrentUser(): Observable<User> {
    return this.http.get<User>(`${this.API_URL}/me`).pipe(
      tap((user) => {
        this.currentUser.set(user);
        localStorage.setItem(this.USER_KEY, JSON.stringify(user));
        this.isAuthenticated.set(true);
      })
    );
  }

  loadCurrentUser(): void {
    const token = this.getAccessToken();
    if (token) {
      this.getCurrentUser().subscribe({
        next: () => {
          this.presenceService.createHubConnection();
        },
        error: () => {
          this.logout();
        }
      });
    }
  }

  logout(): void {
    this.presenceService.stopHubConnection();
    
    localStorage.removeItem(this.ACCESS_TOKEN_KEY);
    localStorage.removeItem(this.REFRESH_TOKEN_KEY);
    localStorage.removeItem(this.USER_KEY);
    this.currentUser.set(null);
    this.isAuthenticated.set(false);
    this.router.navigate(['/login']);
  }

  getAccessToken(): string | null {
    return localStorage.getItem(this.ACCESS_TOKEN_KEY);
  }

  getRefreshToken(): string | null {
    return localStorage.getItem(this.REFRESH_TOKEN_KEY);
  }

  private setAuthData(response: AuthResponse): void {
    localStorage.setItem(this.ACCESS_TOKEN_KEY, response.accessToken);
    localStorage.setItem(this.REFRESH_TOKEN_KEY, response.refreshToken.token);
    this.isAuthenticated.set(true);
  }

  private loadUserFromStorage(): void {
    const token = this.getAccessToken();
    const userStr = localStorage.getItem(this.USER_KEY);
    
    if (token && userStr) {
      try {
        const user = JSON.parse(userStr);
        this.currentUser.set(user);
        this.isAuthenticated.set(true);
        this.loadCurrentUser();
      } catch (error) {
        this.logout();
      }
    }
  }
}