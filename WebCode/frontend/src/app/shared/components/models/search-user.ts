export enum FriendStatus {
    Friend = 1,
    Pending = 2,
    Rejected = 3
  }
  
  export interface SearchUser {
    id: string;
    name: string;
    photoPath?: string;
    isOnline: boolean;
    lastOnline: string;
    friendStatus: FriendStatus;
  }