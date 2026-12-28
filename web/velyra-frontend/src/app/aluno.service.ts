import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Aluno, AlunoInput, Page } from './models';

@Injectable({ providedIn: 'root' })
export class AlunoService {
  constructor(private readonly http: HttpClient) {}
  list(page: number, size: number, filters: { nome: string; email: string; cpf: string; ativo: string }) {
    let params = new HttpParams().set('pageNumber', page).set('pageSize', size);
    if (filters.nome.trim()) params = params.set('nome', filters.nome.trim());
    if (filters.email.trim()) params = params.set('email', filters.email.trim());
    if (filters.cpf.trim()) params = params.set('cpf', filters.cpf.trim());
    if (filters.ativo) params = params.set('ativo', filters.ativo);
    return this.http.get<Page<Aluno>>('/Alunos', { params });
  }
  get(id: string) { return this.http.get<Aluno>(`/Alunos/${id}`); }
  create(input: AlunoInput) { return this.http.post<Aluno>('/Alunos', input); }
  update(id: string, input: AlunoInput) { return this.http.put<void>(`/Alunos/${id}`, input); }
  status(id: string, ativo: boolean) {
    return this.http.put<void>(`/Alunos/${id}/status`, { status: ativo ? 'Ativo' : 'Inativo' });
  }
}
