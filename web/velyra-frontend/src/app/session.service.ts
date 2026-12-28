import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom, Observable, tap } from 'rxjs';
import { Session } from './models';

@Injectable({ providedIn: 'root' })
export class SessionService {
  private current: Session | null = null;
  private generation = 0;
  private refreshing: { generation: number; promise: Promise<boolean> } | null = null;
  private expiryTimer: ReturnType<typeof setTimeout> | undefined;
  readonly authenticated = signal(false);
  readonly expired = signal(false);

  constructor(private readonly http: HttpClient) {}

  login(email: string, senha: string): Observable<Session> {
    return this.http.post<Session>('/api/auth/login', { email, senha }).pipe(tap((s) => this.set(s)));
  }
  token(): string | null { return this.current?.accessToken ?? null; }

  async refresh(): Promise<boolean> {
    if (!this.current) return false;
    const current = this.current;
    const generation = this.generation;
    if (this.refreshing?.generation === generation) return this.refreshing.promise;
    const refreshToken = this.current.refreshToken;
    const pending = firstValueFrom(this.http.post<Session>('/api/auth/refresh', { refreshToken }))
      .then((s) => {
        if (this.current !== current || this.generation !== generation) return false;
        this.set(s);
        return true;
      }, () => {
        if (this.current === current && this.generation === generation) this.logout(true);
        return false;
      })
      .finally(() => { if (this.refreshing?.promise === pending) this.refreshing = null; });
    this.refreshing = { generation, promise: pending };
    return pending;
  }

  logout(expired = false): void {
    this.generation++;
    if (this.expiryTimer) clearTimeout(this.expiryTimer);
    this.expiryTimer = undefined;
    this.current = null;
    this.authenticated.set(false);
    this.expired.set(expired);
  }

  private set(session: Session): void {
    this.generation++;
    this.current = session;
    this.authenticated.set(true);
    this.expired.set(false);
    if (this.expiryTimer) clearTimeout(this.expiryTimer);
    const remaining = Date.parse(session.expiresAt) - Date.now() - 60_000;
    if (Number.isFinite(remaining)) this.expiryTimer = setTimeout(() => void this.refresh(), Math.max(0, remaining));
  }
}
