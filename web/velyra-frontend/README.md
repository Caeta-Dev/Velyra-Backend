# Velyra Angular

Requisitos: Node.js 24.16.0 (Node 24) e npm 11.

```powershell
npm install
$env:VELYRA_TENANT_SLUG = 'academia-vida'
npm start
```

O Angular serve a interface em `http://localhost:4200` e encaminha `/api` e
`/Alunos` para `http://localhost:5282`. A API deve estar em execução nessa
porta. O proxy define `Host: <slug>.localhost:5282` para preservar a resolução
do tenant. Configure `VELYRA_TENANT_SLUG` para a academia de desenvolvimento.

Validações locais:

```powershell
npm test
npm run build
```

Os tokens de sessão existem apenas em memória e são perdidos ao recarregar a
página. Consulte `../../docs/planning/frontend-mvp.md` para o escopo e contratos.
