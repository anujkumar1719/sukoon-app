import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';

export interface AuthResponse {
  token: string;
  userId: number;
  role: 'User' | 'Admin';
  email: string;
  phoneNumber: string;
  message: string;
}

export interface SessionInfo {
  token: string;
  userId: number;
  email: string;
  phoneNumber: string;
  role: 'User' | 'Admin';
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly baseUrl = `${environment.apiUrl}/Auth`;
  private readonly USER_KEY = 'sukoon_user_session';
  private readonly ADMIN_KEY = 'sukoon_admin_session';

  constructor(private http: HttpClient) {}

  registerUser(payload: { email: string; phoneNumber: string; password: string }): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/register`, payload);
  }

  verifyOtp(payload: { emailOrPhone: string; otp: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/verify-otp`, payload).pipe(
      tap((res) => {
        if (res?.token && res.role === 'User') {
          this.saveSession(this.USER_KEY, res);
        }
      })
    );
  }

  loginUser(payload: { emailOrPhone: string; password: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/login`, payload).pipe(
      tap((res) => {
        if (!res?.token || res.role !== 'User') {
          throw new Error('Admin accounts cannot log in through the User portal.');
        }
        this.saveSession(this.USER_KEY, res);
      })
    );
  }

  loginAdmin(payload: { emailOrPhone: string; password: string }): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/admin-login`, payload).pipe(
      tap((res) => {
        if (!res?.token || res.role !== 'Admin') {
          throw new Error('Only Admin profiles can log into the Admin portal.');
        }
        this.saveSession(this.ADMIN_KEY, res);
      })
    );
  }

  registerAdmin(payload: { email: string; phoneNumber: string; password: string }): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/register-admin`, payload);
  }

  forgotPassword(payload: { emailOrPhone: string }): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/forgot-password`, payload);
  }

  resetPassword(payload: { emailOrPhone: string; otp: string; newPassword: string }): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/reset-password`, payload);
  }

  getUserSession(): SessionInfo | null {
    return this.readSession(this.USER_KEY, 'User');
  }

  getAdminSession(): SessionInfo | null {
    return this.readSession(this.ADMIN_KEY, 'Admin');
  }

  isUserLoggedIn(): boolean {
    return this.getUserSession() !== null;
  }

  isAdminLoggedIn(): boolean {
    return this.getAdminSession() !== null;
  }

  logoutUser(): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(this.USER_KEY);
    }
  }

  logoutAdmin(): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.removeItem(this.ADMIN_KEY);
    }
  }

  extractErrorMessage(err: any, fallback: string): string {
    if (err?.error?.message) return err.error.message;
    if (err?.error?.errors) {
      const firstKey = Object.keys(err.error.errors)[0];
      if (firstKey && Array.isArray(err.error.errors[firstKey]) && err.error.errors[firstKey].length > 0) {
        return err.error.errors[firstKey][0];
      }
    }
    return err?.message || fallback;
  }

  private saveSession(key: string, res: AuthResponse): void {
    if (typeof localStorage === 'undefined') return;
    const session: SessionInfo = {
      token: res.token,
      userId: res.userId,
      email: res.email,
      phoneNumber: res.phoneNumber,
      role: res.role
    };
    localStorage.setItem(key, JSON.stringify(session));
  }

  private readSession(key: string, expectedRole: 'User' | 'Admin'): SessionInfo | null {
    if (typeof localStorage === 'undefined') return null;
    const raw = localStorage.getItem(key);
    if (!raw) return null;
    try {
      const parsed: SessionInfo = JSON.parse(raw);
      if (!parsed.token || parsed.role !== expectedRole || this.isTokenExpired(parsed.token)) {
        localStorage.removeItem(key);
        return null;
      }
      return parsed;
    } catch {
      localStorage.removeItem(key);
      return null;
    }
  }

  private isTokenExpired(token: string): boolean {
    try {
      const base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const payload = JSON.parse(atob(base64));
      if (!payload?.exp) return false;
      return Date.now() >= payload.exp * 1000;
    } catch {
      return true;
    }
  }
}