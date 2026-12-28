# Frontend do Velyra

## Stack e execução

O frontend oficial é Angular 20 com TypeScript, servido pelo Angular CLI. O
projeto fica em `web/velyra-frontend`. Use Node.js 24.16.0 ou uma versão Node
24 compatível e npm 11.

```powershell
cd web/velyra-frontend
npm install
$env:VELYRA_TENANT_SLUG = 'academia-vida'
npm start
```

A interface abre em `http://localhost:4200`. O proxy local encaminha `/api` e
`/Alunos` para `http://localhost:5282`, preservando no cabeçalho `Host` o slug
configurado (`academia-vida.localhost:5282` no exemplo). Troque
`VELYRA_TENANT_SLUG` pelo slug real antes de iniciar. O servidor de API precisa
estar em execução na porta 5282. O navegador acessa apenas o servidor Angular;
não há tenantId em campos, parâmetros ou `X-Tenant-Id`.

```powershell
npm test
npm run build
```

## Fluxo entregue

- Login em `POST /api/auth/login`; renovação rotativa em
  `POST /api/auth/refresh`.
- Lista de alunos com paginação e filtros `Nome`, `Email`, `CPF` e `Ativo`.
- Cadastro em `POST /Alunos`; consulta em `GET /Alunos/{id}`; edição em
  `PUT /Alunos/{id}`; ativação/desativação em `PUT /Alunos/{id}/status`.
- Access token e refresh token ficam somente na memória JavaScript. Um reload
  exige novo login. Nenhum token é escrito em localStorage, sessionStorage,
  IndexedDB, cookie ou log. Falha do refresh limpa a sessão.
- O interceptor aplica bearer token somente às chamadas de alunos; login e
  refresh não recebem bearer token.
- Layout adaptável, mensagens de erro e carregamento, navegação por teclado e
  animações curtas desativadas por `prefers-reduced-motion`.

O backend continua responsável por autenticação, autorização e isolamento por
tenant. O tenant é resolvido pelo host e validado contra a identidade do token.
O proxy de desenvolvimento envia o host de academia configurado, sem permitir
que a aplicação escolha outro tenant por payload.

## Próximos fluxos

Planos e pagamentos ainda não fazem parte da interface entregue. Consulte os
controllers e DTOs antes de implementar novos fluxos; não inferir rotas ou
regras de negócio pela interface.
