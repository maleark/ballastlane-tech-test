import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs';
import { API_URLS } from './api.config';
import { AuthResponse, LoginRequest, RegisterRequest, StatusResponse } from '../models/auth.model';

const STORAGE_KEY = 'equipment_inventory_auth';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sessionSignal = signal<AuthResponse | null>(this.loadSession());

  readonly session = this.sessionSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.sessionSignal() !== null);

  get token(): string | null {
    return this.sessionSignal()?.token ?? null;
  }

  login(payload: LoginRequest) {
    return this.http.post<AuthResponse>(`${API_URLS.auth}/auth/login`, payload).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  register(payload: RegisterRequest) {
    return this.http.post<AuthResponse>(`${API_URLS.auth}/auth/register`, payload).pipe(
      tap((res) => this.saveSession(res))
    );
  }

  getPublicStatus() {
    return this.http.get<StatusResponse>(`${API_URLS.auth}/status/public`);
  }

  getProtectedStatus() {
    return this.http.get<StatusResponse>(`${API_URLS.auth}/status/protected`);
  }

  logout(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.sessionSignal.set(null);
  }

  private saveSession(res: AuthResponse): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(res));
    this.sessionSignal.set(res);
  }

  private loadSession(): AuthResponse | null {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as AuthResponse;
    } catch {
      return null;
    }
  }
}
