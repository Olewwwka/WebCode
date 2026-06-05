import { Component, Input, OnDestroy, OnInit, ViewChild, ElementRef, AfterViewChecked, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { firstValueFrom, Subscription } from 'rxjs';
import { ChatMessageDto, ChatParticipantDto, ChatSummaryDto } from '../../models/chat.dto';
import { ChatService } from '../../services/chat.service';
import { ChatSignalRService } from '../../services/chat-signalr.service';
import { ActivatedRoute } from '@angular/router';
import { AuthService } from '../../../auth/services/auth.service';
import { UsersService } from '../../../../shared/services/users.service';
import { UploadService } from '../../../../shared/services/upload.service';
import { UsersSideBarBarModel } from '../../../../shared/components/models/users-sidebar.model';
import { SearchUser, FriendStatus } from '../../../../shared/components/models/search-user';

@Component({
  selector: 'app-chat',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './chat.component.html',
  styleUrls: ['./chat.component.scss']
})
export class ChatComponent implements OnInit, OnDestroy, AfterViewChecked {
  @Input() projectId?: string;
  @Input() compact: boolean = false;
  @ViewChild('messagesContainer') messagesContainer?: ElementRef<HTMLDivElement>;

  chats: ChatSummaryDto[] = [];
  private shouldScrollToBottom = false;
  selectedChat?: ChatSummaryDto;
  messages: ChatMessageDto[] = [];
  newMessage = '';
  directUserId = '';
  friends: UsersSideBarBarModel[] = [];
  searchResults: UsersSideBarBarModel[] = [];
  searchQuery = '';
  loading = false;
  private subs: Subscription[] = [];
  private userNames: Record<string, string> = {};
  private joinedChats = new Set<string>();
  private pendingNameRequests = new Set<string>();
  currentUserId: string | null = null;

  constructor(
    private chatService: ChatService,
    private chatSignalR: ChatSignalRService,
    private route: ActivatedRoute,
    private authService: AuthService,
    private usersService: UsersService,
    private uploadService: UploadService,
    private cdr: ChangeDetectorRef
  ) {}

  async ngOnInit(): Promise<void> {
    const me = await this.resolveCurrentUser();
    this.currentUserId = me?.id ?? null;

    // Подписываемся на события ДО подключения
    this.subs.push(
      this.chatSignalR.messageReceived$.subscribe(({ chatId, message }) => {
        this.ensureUserName(message.senderId);
        if (this.selectedChat?.id === chatId) {
          this.messages = [...this.messages, message];
          this.shouldScrollToBottom = true;
        }
        const chat = this.chats.find(c => c.id === chatId);
        if (chat) {
          chat.lastMessage = message;
        }
        this.cdr.detectChanges();
      }),
      this.chatSignalR.presenceUpdated$.subscribe(update => {
        this.chats = this.chats.map(chat => ({
          ...chat,
          participants: chat.participants.map(p =>
            p.userId === update.userId
              ? { ...p, isOnline: update.isOnline, lastSeenAt: update.lastSeenAt }
              : p
          )
        }));
        this.cdr.detectChanges();
      })
    );

    try {
      await this.chatSignalR.connect();
    } catch (error) {
      console.warn('Chat realtime connection failed, continuing with HTTP chat API:', error);
    }

    if (this.projectId && me?.id) {
      this.loading = true;
      this.chatService.ensureProjectChat(this.projectId, [me.id]).subscribe({
        next: chat => {
          const exists = this.chats.find(c => c.id === chat.id);
          if (!exists) {
            this.chats = [chat, ...this.chats];
          }
          this.ensureJoined(chat.id);
          this.selectChat(chat);
          this.loading = false;
        },
        error: () => {
          this.loadChats();
        },
      });
    } else {
      this.loadChats();
    }

    const userId = this.route.snapshot.queryParamMap.get('userId');
    if (userId && !this.projectId) {
      this.chatService.createDirectChat(userId).subscribe(chat => {
        const exists = this.chats.find(c => c.id === chat.id);
        if (!exists) {
          this.chats = [chat, ...this.chats];
        }
        this.ensureJoined(chat.id);
        this.selectChat(chat);
      });
    }

    this.loadFriends();
  }

  ngOnDestroy(): void {
    this.subs.forEach(s => s.unsubscribe());
  }

  private async resolveCurrentUser() {
    const cached = this.authService.currentUser();

    if (cached) {
      return cached;
    }

    const token = this.authService.getAccessToken();

    if (!token) {
      return null;
    }

    try {
      return await firstValueFrom(this.authService.getCurrentUser());
    } catch {
      return null;
    }
  }

  ngAfterViewChecked(): void {
    if (this.shouldScrollToBottom) {
      this.scrollToBottom();
      this.shouldScrollToBottom = false;
    }
  }

  private scrollToBottom(): void {
    if (this.messagesContainer) {
      const el = this.messagesContainer.nativeElement;
      el.scrollTop = el.scrollHeight;
    }
  }

  loadChats(): void {
    this.loading = true;
    this.chatService.getChats().subscribe({
      next: chats => {
        this.chats = chats;
        chats.forEach(c => this.primeNames(c.participants));
        chats.forEach(c => c.participants.forEach(p => this.ensureUserName(p.userId)));
        chats.forEach(c => this.ensureJoined(c.id));
        
        if (this.projectId) {
          const projectChat = chats.find(c => c.type === 'project' && c.projectId === this.projectId);
          if (projectChat) {
            this.selectChat(projectChat);
          }
        } else if (chats.length && !this.selectedChat) {
          this.selectChat(chats[0]);
        }
      },
      complete: () => (this.loading = false),
      error: () => (this.loading = false)
    });
  }

  selectChat(chat: ChatSummaryDto): void {
    this.selectedChat = chat;
    this.ensureJoined(chat.id);
    this.chatService.getMessages(chat.id).subscribe(messages => {
      this.messages = messages;
      messages.forEach(message => this.ensureUserName(message.senderId));
      this.shouldScrollToBottom = true;
    });
  }

  async sendMessage(): Promise<void> {
    if (!this.selectedChat || !this.newMessage.trim()) {
      return;
    }
    const content = this.newMessage.trim();
    this.newMessage = '';
    try {
      await this.chatSignalR.sendMessage(this.selectedChat.id, content);
    } catch (error) {
      this.chatService.sendMessage(this.selectedChat.id, { content }).subscribe({
        next: (message) => {
          this.ensureUserName(message.senderId);
          this.messages = [...this.messages, message];
          const chat = this.chats.find(c => c.id === this.selectedChat?.id);
          if (chat) {
            chat.lastMessage = message;
          }
          this.shouldScrollToBottom = true;
          this.cdr.detectChanges();
        },
        error: (sendError) => {
          console.error('Failed to send message:', sendError || error);
          this.newMessage = content;
        }
      });
    }
  }

  displayName(participants: ChatParticipantDto[]): string {
    if (!participants?.length) return 'Чат';
    return participants.map(p => this.friendlyName(p)).join(', ');
  }

  chatTitle(chat: ChatSummaryDto): string {
    if (chat.type === 'direct' && this.currentUserId) {
      const other = chat.participants.find(p => p.userId !== this.currentUserId);
      if (other) return this.friendlyName(other);
    }
    return this.displayName(chat.participants);
  }

  onlineLabel(participant: ChatParticipantDto): string {
    if (participant.isOnline) return 'online';
    return participant.lastSeenAt ? `был(а) ${new Date(participant.lastSeenAt).toLocaleString()}` : 'offline';
  }

  resolveName(userId: string): string {
    const fromChat = this.selectedChat?.participants.find(p => p.userId === userId)?.displayName;
    const fromFriends = this.friends.find(f => f.id === userId)?.name;
    const cached = this.userNames[userId];

    const resolved = fromChat || fromFriends || cached;

    if (!resolved) {
      this.ensureUserName(userId);
    }

    return resolved || userId;
  }

  avatarUrl(userId: string): string {
    const fromChat = this.selectedChat?.participants.find(p => p.userId === userId)?.avatarUrl;
    const fromFriends = this.friends.find(f => f.id === userId)?.photoPath;
    return this.uploadService.getAvatarUrl(fromChat || fromFriends);
  }

  friendlyName(participant: ChatParticipantDto): string {
    return (
      participant.displayName ||
      this.friends.find(f => f.id === participant.userId)?.name ||
      this.userNames[participant.userId] ||
      participant.userId
    );
  }

  private primeNames(participants: ChatParticipantDto[]): void {
    participants.forEach(p => {
      if (p.displayName) {
        this.userNames[p.userId] = p.displayName;
      }
    });
  }

  private ensureUserName(userId: string): void {
    if (!userId || this.userNames[userId] || this.pendingNameRequests.has(userId)) {
      return;
    }

    const friend = this.friends.find(f => f.id === userId);
    if (friend?.name) {
      this.userNames[userId] = friend.name;
      return;
    }

    this.pendingNameRequests.add(userId);
    this.usersService.getUserById(userId).subscribe({
      next: user => {
        this.userNames[userId] = user.name || user.id;
        this.pendingNameRequests.delete(userId);
        this.cdr.detectChanges();
      },
      error: () => {
        this.pendingNameRequests.delete(userId);
      }
    });
  }

  createDirectChat(): void {
    if (!this.directUserId.trim()) {
      return;
    }
    this.chatService.createDirectChat(this.directUserId.trim()).subscribe(chat => {
      const exists = this.chats.find(c => c.id === chat.id);
      if (!exists) {
        this.chats = [chat, ...this.chats];
      }
      this.ensureJoined(chat.id);
      this.directUserId = '';
      this.selectChat(chat);
    });
  }

  private ensureJoined(chatId: string): void {
    if (this.joinedChats.has(chatId)) return;
    this.joinedChats.add(chatId);
    this.chatSignalR.joinChat(chatId).catch(error => {
      console.warn('Failed to join chat group:', error);
      this.joinedChats.delete(chatId);
    });
  }

  loadFriends(): void {
    this.usersService.getAllFriends().subscribe({
      next: (friends: UsersSideBarBarModel[]) => {
        this.friends = friends;
      }
    });
  }

  searchUsers(): void {
    const q = this.searchQuery.trim();
    if (q.length < 2) {
      this.searchResults = [];
      return;
    }
    this.usersService.searchUsers(q).subscribe((res: SearchUser[]) => {
      this.searchResults = res.map((r: SearchUser) => ({
        id: r.id,
        name: r.name,
        photoPath: r.photoPath,
        isOnline: false,
        lastOnline: '',
        friendStatus: FriendStatus.None
      }));
    });
  }

  openChatWithUser(userId: string): void {
    this.chatService.createDirectChat(userId).subscribe(chat => {
      const exists = this.chats.find(c => c.id === chat.id);
      if (!exists) {
        this.chats = [chat, ...this.chats];
      }
      this.selectChat(chat);
    });
  }
}
