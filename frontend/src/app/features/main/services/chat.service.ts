import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, of, throwError } from 'rxjs';
import { ChatDetailsDto, ChatSummaryDto, DirectChatRequest, SendMessageRequest, ChatMessageDto } from '../models/chat.dto';

@Injectable({
  providedIn: 'root'
})
export class ChatService {
  private readonly PRIMARY_API_URL = 'http://localhost:5000/api';
  private readonly FALLBACK_API_URL = 'http://localhost:5005/api';

  constructor(private http: HttpClient) {}

  getChats(): Observable<ChatSummaryDto[]> {
    return this.requestWithFallback(apiUrl => this.http.get<ChatSummaryDto[]>(`${apiUrl}/chats`), []);
  }

  getMessages(chatId: string, take = 50): Observable<ChatMessageDto[]> {
    return this.requestWithFallback(
      apiUrl => this.http.get<ChatMessageDto[]>(`${apiUrl}/chats/${chatId}/messages`, {
        params: { take }
      }),
      []
    );
  }

  sendMessage(chatId: string, request: SendMessageRequest): Observable<ChatMessageDto> {
    return this.requestWithFallback(apiUrl => this.http.post<ChatMessageDto>(`${apiUrl}/chats/${chatId}/messages`, request));
  }

  markRead(chatId: string, timestamp: string): Observable<void> {
    return this.requestWithFallback(apiUrl => this.http.post<void>(`${apiUrl}/chats/${chatId}/read`, timestamp));
  }

  createDirectChat(targetUserId: string): Observable<ChatSummaryDto> {
    const payload: DirectChatRequest = { targetUserId };
    return this.requestWithFallback(apiUrl => this.http.post<ChatSummaryDto>(`${apiUrl}/chats/direct`, payload));
  }

  ensureProjectChat(projectId: string, participantIds: string[]): Observable<ChatSummaryDto> {
    return this.requestWithFallback(apiUrl => this.http.post<ChatSummaryDto>(`${apiUrl}/chats/project/${projectId}`, participantIds));
  }

  private requestWithFallback<T>(
    request: (apiUrl: string) => Observable<T>,
    emptyFallback?: T
  ): Observable<T> {
    return request(this.PRIMARY_API_URL).pipe(
      catchError(primaryError => {
        console.warn('Chat gateway unavailable, trying ChatService directly:', primaryError);

        return request(this.FALLBACK_API_URL).pipe(
          catchError(fallbackError => {
            console.error('Chat service unavailable:', fallbackError);

            if (emptyFallback !== undefined) {
              return of(emptyFallback);
            }

            return throwError(() => fallbackError);
          })
        );
      })
    );
  }
}
