import { Injectable, NgZone } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { ChatMessageDto } from '../models/chat.dto';

@Injectable({
  providedIn: 'root'
})
export class ChatSignalRService {
  private hubConnection?: HubConnection;
  private readonly API_URLS = ['http://localhost:5000', 'http://localhost:5005'];
  private readonly ACCESS_TOKEN_KEY = 'access_token';

  messageReceived$ = new Subject<{ chatId: string; message: ChatMessageDto }>();
  messageRead$ = new Subject<{ chatId: string; userId: string; readAt: string }>();
  presenceUpdated$ = new Subject<{ userId: string; isOnline: boolean; lastSeenAt?: string }>();

  constructor(private ngZone: NgZone) {}

  async connect(): Promise<void> {
    const token = localStorage.getItem(this.ACCESS_TOKEN_KEY);
    if (!token) {
      return;
    }

    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      return;
    }

    let lastError: unknown;

    for (const apiUrl of this.API_URLS) {
      this.hubConnection = new HubConnectionBuilder()
        .withUrl(`${apiUrl}/hubs/chat`, {
          accessTokenFactory: () => token,
          withCredentials: true
        })
        .withAutomaticReconnect()
        .build();

      this.registerHandlers();

      try {
        await this.hubConnection.start();
        return;
      } catch (error) {
        lastError = error;
        console.warn(`Chat hub unavailable at ${apiUrl}:`, error);
        this.hubConnection = undefined;
      }
    }

    throw lastError;
  }

  async joinChat(chatId: string): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect();
    }
    await this.hubConnection?.invoke('JoinChat', chatId);
  }

  async leaveChat(chatId: string): Promise<void> {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      await this.hubConnection.invoke('LeaveChat', chatId);
    }
  }

  async sendMessage(chatId: string, content: string): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect();
    }
    await this.hubConnection?.invoke('SendMessage', chatId, content);
  }

  async markRead(chatId: string, readAt: string): Promise<void> {
    if (!this.hubConnection || this.hubConnection.state !== HubConnectionState.Connected) {
      await this.connect();
    }
    await this.hubConnection?.invoke('MarkRead', chatId, readAt);
  }

  private registerHandlers(): void {
    if (!this.hubConnection) {
      return;
    }

    this.hubConnection.on('messageReceived', (chatId: string, message: ChatMessageDto) => {
      this.ngZone.run(() => {
        this.messageReceived$.next({ chatId, message });
      });
    });

    this.hubConnection.on('messageRead', (data: { chatId: string; userId: string; readAt: string }) => {
      this.ngZone.run(() => {
        this.messageRead$.next(data);
      });
    });

    this.hubConnection.on('presenceUpdated', (data: { userId: string; isOnline: boolean; lastSeenAt?: string }) => {
      this.ngZone.run(() => {
        this.presenceUpdated$.next(data);
      });
    });
  }
}
