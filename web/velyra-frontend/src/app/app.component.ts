import { Component, effect, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Aluno, AlunoInput } from './models';
import { SessionService } from './session.service';
import { AlunoService } from './aluno.service';

@Component({
  selector: 'velyra-app', standalone: true, imports: [CommonModule, FormsModule], styleUrl: './app.component.css',
  template: `
    <main class="shell">
      <header><a class="brand" href="/" aria-label="Velyra, início"><span class="brand-mark">v</span> velyra</a>
        @if (session.authenticated()) { <button class="text-button" (click)="logout()">Sair</button> }
      </header>
      @if (!session.authenticated()) {
        <section class="login-card enter" aria-labelledby="login-title">
          <span class="eyebrow">GESTÃO DA ACADEMIA</span><h1 id="login-title">Seu espaço,<br><em>em movimento.</em></h1>
          <p>Acesse seus alunos e mantenha tudo em dia.</p>
          <form (ngSubmit)="login()">
            <label>E-mail<input name="email" type="email" autocomplete="username" required [(ngModel)]="email"></label>
            <label>Senha<input name="password" type="password" autocomplete="current-password" required [(ngModel)]="password"></label>
            <button class="primary" [disabled]="busy()">{{ busy() ? 'Entrando…' : 'Entrar' }}</button>
          </form>
          @if (session.expired()) { <p class="error" role="alert">Sua sessão expirou. Entre novamente.</p> }
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
        </section>
      } @else {
        <section class="workspace enter" aria-labelledby="students-title">
          <div class="heading"><div><span class="eyebrow">GESTÃO</span><h1 id="students-title">Alunos <span class="count">{{ total() }}</span></h1><p>Acompanhe a jornada de cada aluno.</p></div>
            <button class="primary compact" (click)="newAluno()">+ Novo aluno</button></div>
          <div class="toolbar">
            <label>Nome<input name="filter-name" [(ngModel)]="nome" (ngModelChange)="filter()" placeholder="Filtrar nome"></label>
            <label>E-mail<input name="filter-email" [(ngModel)]="emailFilter" (ngModelChange)="filter()" placeholder="Filtrar e-mail"></label>
            <label>CPF<input name="filter-cpf" [(ngModel)]="cpf" (ngModelChange)="filter()" placeholder="Filtrar CPF"></label>
            <label>Situação<select name="filter-status" [(ngModel)]="ativo" (ngModelChange)="filter()"><option value="">Todos</option><option value="true">Ativos</option><option value="false">Inativos</option></select></label>
          </div>
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
          @if (busy()) { <div class="loading" role="status"><span></span> Carregando alunos…</div> }
          @else if (!items().length) { <div class="empty"><span aria-hidden="true">✳</span><h2>Nenhum aluno por aqui</h2><p>Cadastre seu primeiro aluno ou ajuste os filtros.</p></div> }
          @else {
            <div class="table-wrap"><table><caption class="sr-only">Alunos da academia</caption><thead><tr><th>Aluno</th><th>CPF</th><th>Nascimento</th><th>Situação</th><th>Ações</th></tr></thead>
              <tbody>@for (a of items(); track a.id) { <tr><td><strong>{{ a.nome }}</strong><small>{{ a.email }}</small></td><td>{{ a.cpf }}</td><td>{{ a.dataNascimento }}</td><td><span class="pill" [class.inactive]="!a.ativo">{{ a.ativo ? 'Ativo' : 'Inativo' }}</span></td>
                <td><button class="text-button" (click)="edit(a)">Editar</button><button class="text-button" [disabled]="busy()" (click)="toggle(a)">{{ a.ativo ? 'Desativar' : 'Ativar' }}</button></td></tr> }</tbody>
            </table></div>
            <nav class="pagination" aria-label="Paginação"><span>Página {{ page() }} de {{ pages() }}</span><div><button class="secondary" [disabled]="page() <= 1" (click)="move(-1)">Anterior</button><button class="secondary" [disabled]="page() >= pages()" (click)="move(1)">Próxima</button></div></nav>
          }
          @if (editing()) { <div class="backdrop" (click)="editing.set(false)"><section class="dialog" role="dialog" aria-modal="true" aria-labelledby="form-title" (click)="$event.stopPropagation()">
            <button class="close" aria-label="Fechar" (click)="editing.set(false)">×</button><span class="eyebrow">CADASTRO</span><h2 id="form-title">{{ selected() ? 'Editar aluno' : 'Novo aluno' }}</h2>
            <form #f="ngForm" (ngSubmit)="save(f.valid)">
              <label>Nome<input name="nome" maxlength="150" required [(ngModel)]="form.nome"></label>
              <label>E-mail<input name="student-email" type="email" maxlength="150" required [(ngModel)]="form.email"></label>
              <label>CPF<input name="cpf" minlength="11" maxlength="11" pattern="[0-9]{11}" required [(ngModel)]="form.cpf"><small>Informe os 11 dígitos.</small></label>
              <label>Data de nascimento<input name="dataNascimento" type="date" required [(ngModel)]="form.dataNascimento"></label>
              <label>Plano (opcional)<input name="planoId" [(ngModel)]="form.planoId" placeholder="ID do plano"></label>
              @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
              <button class="primary" [disabled]="busy() || !f.valid">{{ busy() ? 'Salvando…' : 'Salvar aluno' }}</button>
            </form>
          </section></div> }
        </section>
      }
    </main>`,
})
export class AppComponent {
  readonly items = signal<Aluno[]>([]); readonly total = signal(0); readonly page = signal(1); readonly pages = signal(1);
  readonly busy = signal(false); readonly error = signal(''); readonly editing = signal(false); readonly selected = signal<Aluno | null>(null);
  private workspaceGeneration = 0;
  nome = ''; emailFilter = ''; cpf = ''; ativo = ''; email = ''; password = '';
  form: AlunoInput = this.empty();
  constructor(readonly session: SessionService, private readonly alunos: AlunoService) {
    effect(() => { if (!this.session.authenticated()) this.resetWorkspace(); });
  }
  private empty(): AlunoInput { return { nome: '', email: '', cpf: '', dataNascimento: '', planoId: null }; }
  login(): void {
    this.busy.set(true); this.error.set('');
    this.session.login(this.email, this.password).subscribe({
      next: () => { this.password = ''; this.load(); },
      error: () => { this.busy.set(false); this.error.set('Não foi possível entrar. Confira seus dados e a academia.'); },
    });
  }
  logout(): void { this.session.logout(); this.resetWorkspace(); }
  filter(): void { this.page.set(1); this.load(); }
  move(delta: number): void { this.page.update((p) => p + delta); this.load(); }
  load(): void {
    const generation = this.workspaceGeneration;
    this.busy.set(true); this.error.set('');
    this.alunos.list(this.page(), 10, { nome: this.nome, email: this.emailFilter, cpf: this.cpf, ativo: this.ativo }).subscribe({
      next: (result) => { if (generation !== this.workspaceGeneration) return; this.items.set(result.items); this.total.set(result.totalCount); this.pages.set(Math.max(1, Math.ceil(result.totalCount / result.pageSize))); this.busy.set(false); },
      error: (e: HttpErrorResponse) => { if (generation === this.workspaceGeneration) this.fail(e); },
    });
  }
  newAluno(): void { this.selected.set(null); this.form = this.empty(); this.error.set(''); this.editing.set(true); }
  edit(aluno: Aluno): void {
    const generation = this.workspaceGeneration;
    this.busy.set(true); this.error.set('');
    this.alunos.get(aluno.id).subscribe({ next: (detail) => {
      if (generation !== this.workspaceGeneration) return;
      this.selected.set(detail); this.form = { nome: detail.nome, email: detail.email, cpf: detail.cpf, dataNascimento: detail.dataNascimento, planoId: detail.planoId };
      this.busy.set(false); this.editing.set(true);
    }, error: (e: HttpErrorResponse) => { if (generation === this.workspaceGeneration) this.fail(e); } });
  }
  save(valid: boolean | null | undefined): void {
    if (!valid) return;
    const generation = this.workspaceGeneration;
    this.busy.set(true); this.error.set('');
    const input = { ...this.form, planoId: this.form.planoId || null };
    const selected = this.selected();
    const request: Observable<unknown> = selected ? this.alunos.update(selected.id, input) : this.alunos.create(input);
    request.subscribe({ next: () => { if (generation !== this.workspaceGeneration) return; this.busy.set(false); this.editing.set(false); this.load(); }, error: (e: HttpErrorResponse) => { if (generation === this.workspaceGeneration) this.fail(e); } });
  }
  toggle(aluno: Aluno): void {
    const generation = this.workspaceGeneration;
    this.busy.set(true); this.error.set('');
    this.alunos.status(aluno.id, !aluno.ativo).subscribe({ next: () => { if (generation === this.workspaceGeneration) this.load(); }, error: (e: HttpErrorResponse) => { if (generation === this.workspaceGeneration) this.fail(e); } });
  }
  private fail(error: HttpErrorResponse): void {
    this.busy.set(false);
    if (error.status === 401) { this.session.logout(true); this.resetWorkspace(); this.error.set('Sua sessão expirou. Entre novamente.'); return; }
    this.error.set(error.status === 400 ? 'Confira os campos informados.' : error.status === 409 ? 'Já existe um aluno com esse CPF.' : error.status === 404 ? 'O registro solicitado não foi encontrado.' : 'Não foi possível concluir. Tente novamente.');
  }
  private resetWorkspace(): void {
    this.workspaceGeneration++;
    this.items.set([]); this.total.set(0); this.page.set(1); this.pages.set(1); this.busy.set(false);
    this.editing.set(false); this.selected.set(null); this.form = this.empty();
    this.nome = ''; this.emailFilter = ''; this.cpf = ''; this.ativo = '';
  }
}
