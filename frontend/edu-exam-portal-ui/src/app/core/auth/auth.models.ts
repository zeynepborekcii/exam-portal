export type UserRole = 'Manager' | 'Teacher' | 'Student';

export interface AuthUser {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  roleDisplayName: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  user: AuthUser;
}

export interface JwtPayload {
  userId?: string;
  email?: string;
  fullName?: string;
  role?: UserRole;
  exp?: number;
}
