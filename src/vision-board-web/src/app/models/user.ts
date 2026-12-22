export type Language = 'ar' | 'en';

export interface User {
  id: string;
  email: string;
  username: string;
  displayName: string;
  preferredLanguage: Language;
  timeZone: string;
  weekStart: number;
}

export interface RegisterRequest {
  email: string;
  displayName: string;
  password: string;
  preferredLanguage: Language;
  timeZone: string;
}

export interface LoginRequest {
  identifier: string;
  password: string;
  rememberMe: boolean;
}
