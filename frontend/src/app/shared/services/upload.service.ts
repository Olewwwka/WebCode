import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class UploadService {
  private readonly API_URL = 'http://localhost:5000/api';

  constructor(private http: HttpClient) {}

  uploadAvatar(file: File): Observable<{ photoPath: string }> {
    const formData = new FormData();
    formData.append('file', file);

    return this.http.post<{ photoPath: string }>(`${this.API_URL}/upload/avatar`, formData);
  }

  deleteAvatar(): Observable<void> {
    return this.http.delete<void>(`${this.API_URL}/upload/avatar`);
  }

  getAvatarUrl(photoPath: string | null | undefined): string {
    if (!photoPath || photoPath.trim() === '') {
      return '';
    }
    if (photoPath.startsWith('http')) {
      return photoPath;
    }
    
    const path = photoPath.startsWith('/') ? photoPath : `/${photoPath}`;
    return `http://localhost:5000${path}`;
  }
}