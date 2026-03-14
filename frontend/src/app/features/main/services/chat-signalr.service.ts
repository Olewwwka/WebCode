import { Injectable, NgZone } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { ChatMessageDto } from '../models/chat.dto';

@Injectable({
  providedIn: 'root'
})
export class ChatSignalRService {
  private hubConnection?: HubConnection;
  private readonly API_URL = 'http://localhost:5000';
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

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${this.API_URL}/hubs/chat`, {
        accessTokenFactory: () => token,
        withCredentials: true
      })
      .withAutomaticReconnect()
      .build();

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

    await this.hubConnection.start();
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
}
