import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Session } from './models';
import { authInterceptor } from './auth.interceptor';
import { SessionService } from './session.service';

const session = (accessToken: string, refreshToken: string): Session => ({
  accessToken, refreshToken, expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
});

describe('SessionService and auth interceptor', () => {
  let sessions: SessionService;
  let http: HttpClient;
  let requests: HttpTestingController;

  beforeEach(() => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [
      provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting(),
    ] });
    sessions = TestBed.inject(SessionService);
    http = TestBed.inject(HttpClient);
    requests = TestBed.inject(HttpTestingController);
  });
  afterEach(() => { sessions?.logout(); requests?.verify(); TestBed.resetTestingModule(); });

  it('keeps login tokens in memory and refreshes with rotation', async () => {
    sessions.login('owner@example.com', 'secret').subscribe();
    requests.expectOne('/api/auth/login').flush(session('access-a', 'refresh-a'));
    expect(sessions.token()).toBe('access-a');
    expect(sessions.authenticated()).toBe(true);
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);

    const refresh = sessions.refresh();
    const request = requests.expectOne('/api/auth/refresh');
    expect(request.request.body).toEqual({ refreshToken: 'refresh-a' });
    request.flush(session('access-b', 'refresh-b'));
    expect(await refresh).toBe(true);
    expect(sessions.token()).toBe('access-b');
  });

  it('attaches access token, refreshes once after 401, then retries', async () => {
    sessions.login('owner@example.com', 'secret').subscribe();
    requests.expectOne('/api/auth/login').flush(session('access-a', 'refresh-a'));
    const response = firstValueFrom(http.get('/Alunos'));
    const initial = requests.expectOne('/Alunos');
    expect(initial.request.headers.get('Authorization')).toBe('Bearer access-a');
    initial.flush({}, { status: 401, statusText: 'Unauthorized' });
    requests.expectOne('/api/auth/refresh').flush(session('access-b', 'refresh-b'));
    await new Promise((resolve) => setTimeout(resolve, 0));
    const retry = requests.expectOne('/Alunos');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer access-b');
    retry.flush({ items: [] });
    await expect(response).resolves.toEqual({ items: [] });
  });

  it('clears all in-memory session state after refresh failure', async () => {
    sessions.login('owner@example.com', 'secret').subscribe();
    requests.expectOne('/api/auth/login').flush(session('access-a', 'refresh-a'));
    const refresh = sessions.refresh();
    requests.expectOne('/api/auth/refresh').flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(await refresh).toBe(false);
    expect(sessions.token()).toBeNull();
    expect(sessions.authenticated()).toBe(false);
    expect(sessions.expired()).toBe(true);
  });

  it('does not restore a session when logout happens during refresh', async () => {
    sessions.login('owner@example.com', 'secret').subscribe();
    requests.expectOne('/api/auth/login').flush(session('access-a', 'refresh-a'));
    const refresh = sessions.refresh();
    const pending = requests.expectOne('/api/auth/refresh');
    sessions.logout();
    pending.flush(session('access-b', 'refresh-b'));
    expect(await refresh).toBe(false);
    expect(sessions.token()).toBeNull();
    expect(sessions.authenticated()).toBe(false);
  });

  it('does not let an old refresh overwrite a newer login', async () => {
    sessions.login('owner@example.com', 'old-secret').subscribe();
    requests.expectOne('/api/auth/login').flush(session('access-a', 'refresh-a'));
    const refresh = sessions.refresh();
    const pending = requests.expectOne('/api/auth/refresh');
    sessions.login('owner@example.com', 'new-secret').subscribe();
    requests.expectOne('/api/auth/login').flush(session('access-new', 'refresh-new'));
    pending.flush(session('access-old-refresh', 'refresh-old-refresh'));
    expect(await refresh).toBe(false);
    expect(sessions.token()).toBe('access-new');
    expect(sessions.authenticated()).toBe(true);
  });
});
