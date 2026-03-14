import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, of } from 'rxjs';
import { ChatDetailsDto, ChatSummaryDto, DirectChatRequest, SendMessageRequest, ChatMessageDto } from '../models/chat.dto';

@Injectable({
  providedIn: 'root'
})
export class ChatService {
  private readonly API_URL = 'http://localhost:5000/api';

  constructor(private http: HttpClient) {}

  getChats(): Observable<ChatSummaryDto[]> {
    return this.http.get<ChatSummaryDto[]>(`${this.API_URL}/chats`).pipe(
      catchError(err => {
        console.error('Failed to load chats', err);
        return of([]);
      })
    );
  }

  getMessages(chatId: string, take = 50): Observable<ChatMessageDto[]> {
    return this.http.get<ChatMessageDto[]>(`${this.API_URL}/chats/${chatId}/messages`, {
      params: { take }
    }).pipe(
      catchError(err => {
        console.error('Failed to load messages', err);
        return of([]);
      })
    );
  }

  sendMessage(chatId: string, request: SendMessageRequest): Observable<ChatMessageDto> {
    return this.http.post<ChatMessageDto>(`${this.API_URL}/chats/${chatId}/messages`, request);
  }

  markRead(chatId: string, timestamp: string): Observable<void> {
    return this.http.post<void>(`${this.API_URL}/chats/${chatId}/read`, timestamp);
  }

  createDirectChat(targetUserId: string): Observable<ChatSummaryDto> {
    const payload: DirectChatRequest = { targetUserId };
    return this.http.post<ChatSummaryDto>(`${this.API_URL}/chats/direct`, payload);
  }

  ensureProjectChat(projectId: string, participantIds: string[]): Observable<ChatSummaryDto> {
    return this.http.post<ChatSummaryDto>(`${this.API_URL}/chats/project/${projectId}`, participantIds);
  }
}
