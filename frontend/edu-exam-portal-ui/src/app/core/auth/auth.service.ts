import { HttpClient } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';

import { AuthUser, JwtPayload, LoginRequest, LoginResponse, UserRole } from './auth.models';

const tokenKey = 'eduExamPortal.token';
const userKey = 'eduExamPortal.user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly userSignal = signal<AuthUser | null>(this.loadUser());

  readonly user = this.userSignal.asReadonly();
  readonly isAuthenticated = computed(() => !!this.getToken() && !!this.userSignal());

  constructor(
    private readonly http: HttpClient,
    private readonly router: Router,
  ) {}

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', request).pipe(
      tap((response) => {
        localStorage.setItem(tokenKey, response.token);
        localStorage.setItem(userKey, JSON.stringify(response.user));
        this.userSignal.set(response.user);
      }),
    );
  }

  me(): Observable<AuthUser> {
    return this.http.get<AuthUser>('/api/auth/me').pipe(
      tap((user) => {
        localStorage.setItem(userKey, JSON.stringify(user));
        this.userSignal.set(user);
      }),
    );
  }

  logout(): void {
    localStorage.removeItem(tokenKey);
    localStorage.removeItem(userKey);
    this.userSignal.set(null);
    this.router.navigateByUrl('/login');
  }

  getToken(): string | null {
    const token = localStorage.getItem(tokenKey);
    if (!token) {
      return null;
    }

    const payload = this.decodeToken(token);
    if (payload?.exp && payload.exp * 1000 <= Date.now()) {
      this.logout();
      return null;
    }

    return token;
  }

  redirectToRoleDashboard(role: UserRole): void {
    this.router.navigateByUrl(this.getDashboardUrl(role));
  }

  getDashboardUrl(role: UserRole): string {
    switch (role) {
      case 'Manager':
        return '/manager/dashboard';
      case 'Teacher':
        return '/teacher/dashboard';
      case 'Student':
        return '/student/dashboard';
    }
  }

  private loadUser(): AuthUser | null {
    const token = localStorage.getItem(tokenKey);
    const storedUser = localStorage.getItem(userKey);
    if (!token || !storedUser) {
      return null;
    }

    const payload = this.decodeToken(token);
    if (payload?.exp && payload.exp * 1000 <= Date.now()) {
      localStorage.removeItem(tokenKey);
      localStorage.removeItem(userKey);
      return null;
    }

    try {
      return JSON.parse(storedUser) as AuthUser;
    } catch {
      localStorage.removeItem(userKey);
      return null;
    }
  }

  private decodeToken(token: string): JwtPayload | null {
    const parts = token.split('.');
    if (parts.length !== 3) {
      return null;
    }

    try {
      const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
      const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
      return JSON.parse(atob(padded)) as JwtPayload;
    } catch {
      return null;
    }
  }
}
