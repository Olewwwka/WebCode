import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ChangeRecordDto } from '../models/collaboration.dto';

export interface FileHistoryDto {
  id: string;
  fileId: string;
  userId: string;
  userName: string;
  patch: string;
  previousContent?: string;
  startLine: number;
  endLine: number;
  changeType: string;
  timestamp: string;
}

@Injectable({
  providedIn: 'root'
})
export class CollaborationApiService {
  private readonly COLLAB_API_URL = 'http://localhost:5000/api/collaboration';
  private readonly FILE_API_URL = 'http://localhost:5000/api/v1';

  constructor(private http: HttpClient) {}


  getHistory(projectId: string, fileId: string, take: number = 50): Observable<FileHistoryDto[]> {
    const params = new HttpParams().set('take', take.toString());
    return this.http.get<FileHistoryDto[]>(`${this.FILE_API_URL}/projects/${projectId}/files/${fileId}/history`, { params });
  }

  getPresence(projectId: string): Observable<{ fileId: string; participants: any[] }[]> {
    return this.http.get<{ fileId: string; participants: any[] }[]>(`${this.COLLAB_API_URL}/projects/${projectId}/presence`);
  }
}

