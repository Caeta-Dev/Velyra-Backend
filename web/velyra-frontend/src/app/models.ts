export interface Session { accessToken:string; refreshToken:string; expiresAt:string }
export interface Aluno { id:string; nome:string; email:string; cpf:string; dataNascimento:string; ativo:boolean; planoId:string|null; tenantId:string }
export interface AlunoInput { nome:string; email:string; cpf:string; dataNascimento:string; planoId:string|null }
export interface Page<T> { items:T[]; pageNumber:number; pageSize:number; totalCount:number }
