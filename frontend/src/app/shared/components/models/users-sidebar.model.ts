import { FriendStatus } from "./search-user";

export interface UsersSideBarBarModel {
  id: string;
  name: string;
  photoPath?: string;
  isOnline: boolean;
  lastOnline: string;
  friendStatus?: FriendStatus;
}