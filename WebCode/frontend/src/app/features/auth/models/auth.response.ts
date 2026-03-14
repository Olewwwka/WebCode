export interface RefreshToken {
    token: string;
    userId: string;
    createdAt: string;
    expiresAt: string;
    isExpired: boolean;
  }
  
  export interface AuthResponse {
    accessToken: string;
    refreshToken: RefreshToken;
  }