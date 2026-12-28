import { TestBed, ComponentFixture } from '@angular/core/testing';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { AppComponent } from './app.component';
import { SessionService } from './session.service';

const auth = () => ({ accessToken: 'access', refreshToken: 'refresh', expiresAt: new Date(Date.now() + 3_600_000).toISOString() });
const page = { items: [], pageNumber: 1, pageSize: 10, totalCount: 0 };

describe('AppComponent student workflow', () => {
  let fixture: ComponentFixture<AppComponent>;
  let component: AppComponent;
  let http: HttpTestingController;
  let sessions: SessionService;

  beforeEach(() => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ imports: [AppComponent], providers: [
      provideHttpClient(withInterceptors([])), provideHttpClientTesting(),
    ] });
    fixture = TestBed.createComponent(AppComponent);
    component = fixture.componentInstance;
    http = TestBed.inject(HttpTestingController);
    sessions = TestBed.inject(SessionService);
    fixture.detectChanges();
  });
  afterEach(() => { sessions?.logout(); http?.verify(); TestBed.resetTestingModule(); });

  it('shows loading during login and loads the first page on success', () => {
    component.email = 'owner@example.com'; component.password = 'secret';
    component.login(); fixture.detectChanges();
    expect(component.busy()).toBe(true);
    http.expectOne('/api/auth/login').flush(auth());
    const list = http.expectOne((request) => request.url === '/Alunos' && request.params.get('pageNumber') === '1');
    expect(component.session.authenticated()).toBe(true);
    list.flush(page);
    fixture.detectChanges();
    expect(component.busy()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Nenhum aluno por aqui');
  });

  it('shows login API errors without creating a session', () => {
    component.login();
    http.expectOne('/api/auth/login').flush({ title: 'Unauthorized' }, { status: 401, statusText: 'Unauthorized' });
    fixture.detectChanges();
    expect(component.session.authenticated()).toBe(false);
    expect(component.error()).toContain('Não foi possível entrar');
  });

  it('blocks invalid form submission and creates a valid student', () => {
    component.session.login('owner@example.com', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(auth());
    component.load(); http.expectOne((request) => request.url === '/Alunos').flush(page);
    component.newAluno();
    component.save(false);
    http.expectNone((request) => request.url === '/Alunos' && request.method === 'POST');
    component.form = { nome: 'Aluno', email: 'aluno@example.com', cpf: '05391510929', dataNascimento: '2000-01-01', planoId: null };
    component.save(true);
    const create = http.expectOne('/Alunos');
    expect(create.request.method).toBe('POST');
    create.flush({ id: 'student-1', ...component.form, ativo: true });
    http.expectOne((request) => request.url === '/Alunos').flush({ ...page, totalCount: 1, items: [{ id: 'student-1', ...component.form, ativo: true }] });
    expect(component.editing()).toBe(false);
    expect(component.total()).toBe(1);
  });

  it('queries details before editing, then updates and changes status', () => {
    component.session.login('owner@example.com', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(auth());
    const student = { id: 'student-1', tenantId: 'tenant-1', nome: 'Aluno', email: 'a@example.com', cpf: '05391510929', dataNascimento: '2000-01-01', planoId: null, ativo: true };
    component.load(); http.expectOne((request) => request.url === '/Alunos').flush({ ...page, totalCount: 1, items: [student] });
    component.edit(student);
    http.expectOne('/Alunos/student-1').flush(student);
    component.form.nome = 'Aluno alterado'; component.save(true);
    const update = http.expectOne('/Alunos/student-1');
    expect(update.request.method).toBe('PUT'); update.flush(null);
    http.expectOne((request) => request.url === '/Alunos').flush({ ...page, totalCount: 1, items: [{ ...student, nome: 'Aluno alterado' }] });
    component.toggle({ ...student, ativo: true });
    const status = http.expectOne('/Alunos/student-1/status');
    expect(status.request.body).toEqual({ status: 'Inativo' }); status.flush(null);
    http.expectOne((request) => request.url === '/Alunos').flush(page);
  });

  it('shows API validation errors', () => {
    component.session.login('owner@example.com', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(auth());
    component.newAluno();
    component.form = { nome: 'Aluno', email: 'a@example.com', cpf: '12345678901', dataNascimento: '2000-01-01', planoId: null };
    component.save(true);
    http.expectOne('/Alunos').flush({ title: 'Bad Request' }, { status: 400, statusText: 'Bad Request' });
    expect(component.error()).toBe('Confira os campos informados.');
  });

  it('sends only backend-supported filters and pagination parameters', () => {
    component.session.login('owner@example.com', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(auth());
    component.nome = 'Ana'; component.emailFilter = 'ana@example.com'; component.cpf = '05391510929'; component.ativo = 'false';
    component.filter();
    const request = http.expectOne((r) => r.url === '/Alunos');
    expect(request.request.params.get('pageNumber')).toBe('1');
    expect(request.request.params.get('pageSize')).toBe('10');
    expect(request.request.params.get('nome')).toBe('Ana');
    expect(request.request.params.get('email')).toBe('ana@example.com');
    expect(request.request.params.get('cpf')).toBe('05391510929');
    expect(request.request.params.get('ativo')).toBe('false');
    request.flush(page);
  });

  it('shows missing student errors and duplicate CPF conflicts', () => {
    component.session.login('owner@example.com', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(auth());
    const student = { id: 'missing', tenantId: 'tenant-1', nome: 'Aluno', email: 'a@example.com', cpf: '05391510929', dataNascimento: '2000-01-01', planoId: null, ativo: true };
    component.edit(student);
    http.expectOne('/Alunos/missing').flush({}, { status: 404, statusText: 'Not Found' });
    expect(component.error()).toBe('O registro solicitado não foi encontrado.');
    component.newAluno();
    component.form = { nome: 'Aluno', email: 'a@example.com', cpf: '30030030030', dataNascimento: '2000-01-01', planoId: null };
    component.save(true);
    http.expectOne((r) => r.url === '/Alunos' && r.method === 'POST').flush({}, { status: 409, statusText: 'Conflict' });
    expect(component.error()).toBe('Já existe um aluno com esse CPF.');
  });

  it('clears editor and ignores list responses after logout', () => {
    component.session.login('owner@example.com', 'secret').subscribe();
    http.expectOne('/api/auth/login').flush(auth());
    component.newAluno();
    component.form.nome = 'Dados da sessão';
    component.load();
    const pending = http.expectOne((r) => r.url === '/Alunos');
    component.logout();
    pending.flush({ ...page, items: [{ id: 'student-1', nome: 'stale' }], totalCount: 1 });
    expect(component.session.authenticated()).toBe(false);
    expect(component.items()).toEqual([]);
    expect(component.total()).toBe(0);
    expect(component.editing()).toBe(false);
    expect(component.selected()).toBeNull();
    expect(component.form.nome).toBe('');
  });
});
