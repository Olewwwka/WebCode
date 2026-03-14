import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { NotificationDto, NotificationStatus, UnreadCountResponse } from '../models/notification.dto';

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private http = inject(HttpClient);
  private readonly apiUrl = 'http://localhost:5000/api/notifications';

  getNotifications(
    status?: NotificationStatus,
    limit?: number,
    cursor?: Date
  ): Observable<NotificationDto[]> {
    let params = new HttpParams();
    if (status !== undefined) {
      params = params.set('status', status.toString());
    }
    if (limit !== undefined) {
      params = params.set('limit', limit.toString());
    }
    if (cursor) {
      params = params.set('cursor', cursor.toISOString());
    }

    return this.http.get<NotificationDto[]>(this.apiUrl, { params });
  }

  getUnreadCount(): Observable<UnreadCountResponse> {
    return this.http.get<UnreadCountResponse>(`${this.apiUrl}/unread/count`);
  }

  markAsRead(id: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/read`, {});
  }

  markAllAsRead(before?: Date): Observable<void> {
    let params = new HttpParams();
    if (before) {
      params = params.set('before', before.toISOString());
    }
    return this.http.post<void>(`${this.apiUrl}/read-all`, {}, { params });
  }
}
