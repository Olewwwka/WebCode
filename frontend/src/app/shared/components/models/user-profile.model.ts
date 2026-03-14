export interface UserProfile {
  id: string;
  name: string;
  email: string;
  role: string;
  photoPath?: string;
  telegramId?: string | null;
  isOnline: boolean;
  lastOnline: string;
}


