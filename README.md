<div align="center">

# 🚀 Velyra ERP

### Gestão inteligente para empresas em crescimento.

Sistema ERP moderno, modular e escalável desenvolvido com **.NET 10**, **SQL Server** e **React**, seguindo os princípios de **Clean Architecture**, **DDD** e boas práticas de Engenharia de Software.

![Status](https://img.shields.io/badge/status-em%20desenvolvimento-blue)
![.NET](https://img.shields.io/badge/.NET-10-purple)
![C#](https://img.shields.io/badge/C%23-14-239120)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927)
![React](https://img.shields.io/badge/React-19-61DAFB)
![TypeScript](https://img.shields.io/badge/TypeScript-5-3178C6)
![License](https://img.shields.io/badge/license-MIT-success)

</div>

---

# 📖 Sobre o Projeto

O **Velyra ERP** é uma plataforma de gestão empresarial desenvolvida para centralizar processos operacionais, relacionamento com clientes (CRM), gestão financeira, indicadores estratégicos e integrações.

O projeto nasceu da necessidade de substituir processos baseados em planilhas e aplicações isoladas por uma solução moderna, auditável, escalável e preparada para evolução como **Software as a Service (SaaS)**.

Mais do que um ERP, o Velyra é um projeto construído para aplicar conceitos modernos de Engenharia de Software, arquitetura limpa e desenvolvimento orientado ao domínio.

---

# 🎯 Objetivos

- Centralizar informações operacionais
- Automatizar processos internos
- Reduzir atividades manuais
- Garantir rastreabilidade dos dados
- Facilitar integrações
- Gerar indicadores estratégicos em tempo real
- Preparar a aplicação para arquitetura Multi-Tenant

---

# 🏛 Arquitetura

O Velyra foi projetado utilizando padrões amplamente adotados pelo mercado para garantir escalabilidade e facilidade de manutenção.

## Princípios

- Clean Architecture
- Domain-Driven Design (DDD)
- SOLID
- Separation of Concerns
- Repository Pattern
- Unit of Work
- Dependency Injection
- RESTful APIs
- Code First
- Multi-Tenant Ready

---

# 💻 Stack Tecnológica

## Backend

- .NET 10
- ASP.NET Core Web API
- C# 14
- Entity Framework Core

## Banco de Dados

- SQL Server
- SQL Views
- Stored Procedures
- Functions

## Frontend

- React
- TypeScript

## Integrações

- Google Apps Script
- REST APIs

## Analytics

- Looker Studio

## Ferramentas

- Git
- GitHub
- Swagger / OpenAPI
- Notion

---

# 📂 Estrutura do Projeto

```text
Velyra-ERP
│
├── src
│   ├── Velyra.Api
│   ├── Velyra.Application
│   ├── Velyra.Domain
│   ├── Velyra.Infrastructure
│   ├── Velyra.Persistence
│   └── Velyra.Shared
│
├── tests
│   ├── Velyra.UnitTests
│   ├── Velyra.IntegrationTests
│   └── Velyra.ApiTests
│
├── database
│   ├── schemas
│   ├── seeds
│   ├── views
│   ├── procedures
│   ├── functions
│   └── scripts
│
├── docs
│   ├── arquitetura
│   ├── database
│   ├── api
│   ├── roadmap
│   ├── backlog
│   ├── adr
│   ├── mermaid
│   ├── assets
│   └── templates
│
└── .github

```

---

# 📐 Arquitetura da Aplicação

```mermaid
graph TD

React --> API

AppsScript --> API

API --> Application

Application --> Domain

Application --> Persistence

Persistence --> SQLServer

SQLServer --> LookerStudio
```

---

# 🗄 Banco de Dados

O banco foi modelado utilizando SQL Server e organizado por domínios.

| Schema | Responsabilidade |
|----------|----------------|
| core | Estrutura principal |
| crm | Clientes e relacionamento |
| financeiro | Cobranças e pagamentos |
| seguranca | Autenticação e auditoria |
| config | Configurações |
| analytics | Views e indicadores |

---

# 🔄 Fluxo de Desenvolvimento

Todo desenvolvimento segue o mesmo fluxo.

```text
Regra de Negócio

↓

User Story

↓

Modelagem

↓

Dicionário de Dados

↓

SQL Server

↓

Entity Framework

↓

API

↓

Testes

↓

Frontend

↓

Dashboard
```

---

# 🚀 Como Executar

## Pré-requisitos

- .NET 10 SDK
- SQL Server 2022
- Visual Studio 2022 ou Visual Studio Code
- Git

---

## Clonar o projeto

```bash
git clone https://github.com/seu-usuario/velyra.git
```

```bash
cd Velyra
```

---

## Restaurar dependências

```bash
dotnet restore
```

---

## Executar a API

```bash
dotnet run --project src/Velyra.Api
```

---

## Aplicar as Migrations

```bash
dotnet ef database update
```

---

## 🧪 Testes e Qualidade de Código

O projeto conta com uma estrutura moderna de testes automatizados utilizando **xUnit**, **FluentAssertions**, **NSubstitute** e **Testcontainers** (SQL Server).

Para mais detalhes sobre as decisões e estrutura dos testes, consulte o [ADR 0001: Estratégia de Testes](file:///d:/PROJETOS/Velyra-ERP/docs/adr/0001-estrategia-testes.md).

### Executar todos os testes
```bash
dotnet test src/Velyra.slnx
```

### Executar testes por tipo
*   **Unitários:** `dotnet test tests/Velyra.UnitTests`
*   **Integração:** `dotnet test tests/Velyra.IntegrationTests`
*   **API (End-to-End):** `dotnet test tests/Velyra.ApiTests`

### Inspeção de Vulnerabilidades de Segurança (Pacotes)
Para verificar vulnerabilidades conhecidas nos pacotes do projeto (incluindo transitivos):
```bash
dotnet list src/Velyra.slnx package --vulnerable --include-transitive
```

---

# 📚 Documentação

Toda documentação do projeto está organizada no Notion.

- Arquitetura
- Modelagem de Dados
- Endpoints
- Roadmap
- Sprint Planning
- Backlog
- ADRs

---

# 🛣 Roadmap

## Fundação

- [x] Arquitetura
- [x] Modelagem de Dados
- [x] Documentação
- [ ] Banco SQL Server
- [ ] Entity Framework
- [ ] API Base

## Core

- [ ] Empresa
- [ ] Usuários
- [ ] Perfis
- [ ] Permissões

## CRM

- [ ] Clientes
- [ ] Contratos
- [ ] Planos

## Financeiro

- [ ] Cobranças
- [ ] Pagamentos
- [ ] Categorias
- [ ] Centro de Custos

## Segurança

- [ ] JWT
- [ ] Refresh Token
- [ ] Auditoria

## Analytics

- [ ] Views SQL
- [ ] KPIs
- [ ] Dashboard Looker Studio

---

# 🤝 Contribuição

O desenvolvimento segue uma abordagem incremental.

Toda funcionalidade deve:

- possuir documentação;
- respeitar a arquitetura definida;
- seguir as convenções do projeto;
- possuir critérios de aceite;
- ser revisada antes da integração.

---

# 📄 Licença

Este projeto está licenciado sob a licença MIT.

---

<div align="center">

### Desenvolvido com .NET, SQL Server e React.

**Velyra ERP — Onde gestão, dados e tecnologia trabalham juntos.**

</div>
