import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, of } from 'rxjs';
import { SearchUser } from '../components/models/search-user';
import { UsersSideBarBarModel } from '../components/models/users-sidebar.model';
import { UserProfile } from '../components/models/user-profile.model';

@Injectable({
  providedIn: 'root'
})
export class UsersService {
  private readonly API_URL = 'http://localhost:5000/api';

  constructor(private http: HttpClient) {}

  searchUsers(query: string): Observable<SearchUser[]> {
    if (!query || query.trim().length < 2) {
      return of([]);
    }

    return this.http.get<SearchUser[]>(`${this.API_URL}/users/search`, {
      params: { query: query.trim() }
    }).pipe(
      catchError((error) => {
        console.error('Search users error:', error);
        return of([]);
      })
    );
  }

  sendFriendRequest(friendId: string): Observable<any> {
    return this.http.post(`${this.API_URL}/friends/friends/send`, null, {
      params: { friendId }
    });
  }

  getAllFriends(): Observable<UsersSideBarBarModel[]> {
    return this.http.get<UsersSideBarBarModel[]>(`${this.API_URL}/friends/friends`).pipe(
      catchError((error) => {
        console.error('Get friends error:', error);
        return of([]);
      })
    );
  }

  getIncomingRequests(): Observable<UsersSideBarBarModel[]> {
    return this.http.get<UsersSideBarBarModel[]>(`${this.API_URL}/friends/friends/incoming`).pipe(
      catchError((error) => {
        console.error('Get incoming requests error:', error);
        return of([]);
      })
    );
  }

  getOutgoingRequests(): Observable<UsersSideBarBarModel[]> {
    return this.http.get<UsersSideBarBarModel[]>(`${this.API_URL}/friends/friends/outgoing`).pipe(
      catchError((error) => {
        console.error('Get outgoing requests error:', error);
        return of([]);
      })
    );
  }

  acceptFriendRequest(friendId: string): Observable<any> {
    return this.http.post(`${this.API_URL}/friends/friends/accept`, null, {
      params: { friendId }
    });
  }

  declineFriendRequest(friendId: string): Observable<any> {
    return this.http.post(`${this.API_URL}/friends/friends/decline`, null, {
      params: { friendId }
    });
  }

  removeFriend(friendId: string): Observable<any> {
    return this.http.delete(`${this.API_URL}/friends/friends/remove`, {
      params: { friendId }
    });
  }

  getUserById(userId: string): Observable<UserProfile> {
    return this.http.get<UserProfile>(`${this.API_URL}/users/${userId}`).pipe(
      catchError((error) => {
        console.error('Get user error:', error);
        throw error;
      })
    );
  }

  updateMe(payload: { name: string; email: string; telegramId?: string | null }): Observable<void> {
    return this.http.put<void>(`${this.API_URL}/users/me`, payload);
  }
}