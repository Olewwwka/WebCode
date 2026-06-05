import { Injectable, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class FriendsSignalRService {
  private hubConnection?: HubConnection;
  private readonly API_URL = 'http://localhost:5000';
  private readonly ACCESS_TOKEN_KEY = 'access_token';
  private connected = signal(false);

  requestReceived$ = new Subject<{ fromUserId: string }>();
  requestAccepted$ = new Subject<{ userId: string }>();
  requestDeclined$ = new Subject<{ userId: string }>();
  friendRemoved$ = new Subject<{ userId: string }>();
  outgoingRequestCreated$ = new Subject<{ userId: string }>();

  async connect(): Promise<void> {
    if (this.connected()) return;

    const token = localStorage.getItem(this.ACCESS_TOKEN_KEY);
    if (!token) return;

    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Connected) {
      this.connected.set(true);
      return;
    }

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${this.API_URL}/hubs/friends`, {
        accessTokenFactory: () => token,
        withCredentials: true
      })
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('FriendRequestReceived', (payload: { fromUserId: string }) => {
      this.requestReceived$.next(payload);
    });

    this.hubConnection.on('FriendRequestAccepted', (payload: { userId: string }) => {
      this.requestAccepted$.next(payload);
    });

    this.hubConnection.on('FriendRequestDeclined', (payload: { userId: string }) => {
      this.requestDeclined$.next(payload);
    });

    this.hubConnection.on('FriendRemoved', (payload: { userId: string }) => {
      this.friendRemoved$.next(payload);
    });

    await this.hubConnection.start().catch(() => {});
    this.connected.set(this.hubConnection.state === HubConnectionState.Connected);
  }

  async disconnect(): Promise<void> {
    if (this.hubConnection && this.hubConnection.state !== HubConnectionState.Disconnected) {
      await this.hubConnection.stop();
    }
    this.connected.set(false);
  }

  notifyOutgoingRequestCreated(userId: string): void {
    this.outgoingRequestCreated$.next({ userId });
  }
}
