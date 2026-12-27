# 🚀 Velyra ERP

> Plataforma de gestão para academias e profissionais do esporte.

O **Velyra ERP** é um sistema de gestão desenvolvido para centralizar alunos, operação e financeiro em um único ambiente.

O projeto nasceu da necessidade de substituir controles baseados em planilhas e processos dispersos por uma plataforma moderna, segura e escalável.

O foco inicial está no gerenciamento do ciclo de vida do aluno, desde seu cadastro até pagamentos, presença, evolução e graduação.

> ⚠️ **Status:** projeto em desenvolvimento — V1 / MVP.

---

## 🎯 Objetivo

O Velyra busca permitir que academias, personal trainers e profissionais do esporte gerenciem sua operação sem depender de múltiplas planilhas e ferramentas desconectadas.

A plataforma foi planejada para oferecer:

- 👤 Gestão de alunos
- 💰 Controle financeiro
- 📅 Gestão de aulas
- 🥋 Evolução e graduação
- 📊 Relatórios
- 📧 Comunicação por e-mail
- 🔐 Controle de acesso
- 🏢 Estrutura preparada para Multi-Tenant

---

## 💡 Problema

Pequenas academias e profissionais do esporte frequentemente dependem de:

- Planilhas;
- Anotações manuais;
- Aplicativos diferentes para cada necessidade;
- Controle financeiro separado;
- Comunicação manual com alunos;
- Falta de histórico centralizado.

O Velyra propõe centralizar esses processos em uma única plataforma.

---

## 🏗️ Arquitetura

O projeto utiliza uma arquitetura organizada por responsabilidades:

```text
Velyra ERP
│
├── src/
│   ├── Velyra.Api
│   ├── Velyra.Application
│   ├── Velyra.Domain
│   ├── Velyra.Infrastructure
│   ├── Velyra.Persistence
│   └── Velyra.Shared
│
├── tests/
│   ├── Velyra.UnitTests
│   ├── Velyra.IntegrationTests
│   └── Velyra.ApiTests
│
└── docs/
    ├── adr/
    ├── arquitetura/
    ├── banco/
    ├── api/
    ├── backlog/
    └── roadmap/
````

### Camadas

| Projeto                 | Responsabilidade                          |
| ----------------------- | ----------------------------------------- |
| `Velyra.Api`            | HTTP, endpoints e composição da aplicação |
| `Velyra.Application`    | Casos de uso e regras de aplicação        |
| `Velyra.Domain`         | Domínio e regras de negócio               |
| `Velyra.Persistence`    | Persistência e Entity Framework Core      |
| `Velyra.Infrastructure` | Integrações e infraestrutura externa      |
| `Velyra.Shared`         | Componentes compartilhados                |

---

## 🧰 Stack

### Backend

* .NET 10
* C#
* ASP.NET Core
* Entity Framework Core
* SQL Server

### Testes

* xUnit
* FluentAssertions
* NSubstitute
* Testcontainers
* WebApplicationFactory

### Desenvolvimento

* Git
* GitHub
* Docker
* Docker Desktop

---

## 🧪 Estratégia de Testes

O projeto segue uma abordagem baseada na **Pirâmide de Testes**.

```text
             ┌──────────────┐
             │   API / E2E  │
             │     ~10%     │
             ├──────────────┤
             │ Integração   │
             │     ~20%     │
             ├──────────────┤
             │   Unitários  │
             │     ~70%     │
             └──────────────┘
```

### Testes Unitários

Validam regras isoladas de domínio e aplicação.

### Testes de Integração

Validam persistência e integração entre componentes utilizando **SQL Server real em containers**.

### Testes de API

Validam os endpoints HTTP utilizando `WebApplicationFactory`.

---

## 🐳 Testes de Persistência

Os testes de integração utilizam **Testcontainers** para executar SQL Server real durante os testes.

Isso permite validar:

* Persistência de entidades;
* Relacionamentos;
* Restrições;
* Comportamento do Entity Framework Core;
* Migrações;
* Comportamento real do SGBD.

A infraestrutura é criada e destruída automaticamente durante a execução da suíte.

---

## ✅ Estado atual

### Sprint 1 — Fundação inicial

🟢 **Concluída**

### Sprint 2 — Fundação, Persistência e Qualidade

🟢 **Concluída — 100%**

Principais resultados:

* Estrutura da solução consolidada;
* Arquitetura em camadas;
* Estratégia de testes definida;
* Projetos de testes separados;
* Legado de importação financeira removido;
* Testes de persistência implementados;
* SQL Server real validado via Testcontainers;
* Testes unitários, integração e API executando.

### Última validação

```text
Total:      7
Aprovados:  7
Falhas:     0
Ignorados:  0
```

Comando utilizado:

```bash
dotnet test src/Velyra.slnx
```

---

## 📋 MVP

O MVP prioriza:

* [ ] Login e controle de acesso
* [ ] Cadastro de alunos
* [ ] Manutenção de cadastro
* [ ] Registro e controle de pagamentos
* [ ] Envio de e-mails

Funcionalidades adicionais serão implementadas progressivamente.

---

## 🗺️ Roadmap

O projeto está sendo desenvolvido de forma incremental.

### Fundação

* [x] Estrutura da solução
* [x] Arquitetura inicial
* [x] Persistência
* [x] Estratégia de testes
* [x] Testes de integração da persistência

### MVP

* [ ] Autenticação
* [ ] Autorização
* [ ] Gestão de alunos
* [ ] Gestão financeira
* [ ] Comunicação por e-mail

### Evolução

* [ ] Gestão de aulas
* [ ] Presença
* [ ] Graduação
* [ ] Relatórios
* [ ] Analytics
* [ ] Multi-Tenant completo
* [ ] Integrações de pagamento

---

## 📚 Documentação

A documentação técnica do projeto está organizada em:

* Arquitetura
* Banco de dados
* API
* Regras de negócio
* ADRs
* Estratégia de testes
* Backlog
* Roadmap

### Documentação principal

* [Visão do Produto](docs/visao-produto.md)
* [Arquitetura](docs/arquitetura/)
* [Banco de Dados](docs/banco/)
* [API](docs/api/)
* [ADRs](docs/adr/)
* [Roadmap](docs/roadmap/)

> A documentação de produto e planejamento também é mantida no Notion.

---

## 🔐 Segurança

O projeto considera desde sua arquitetura inicial:

* Separação de responsabilidades;
* Controle de acesso;
* Rastreabilidade de ações;
* Isolamento entre tenants;
* Proteção de dados;
* Princípios aplicáveis da LGPD;
* Verificação de vulnerabilidades de dependências.

---

## 💻 Desenvolvimento

### Pré-requisitos

* .NET 10 SDK
* Docker Desktop
* Git

### Clonar

```bash
git clone https://github.com/J-Caeta/Velyra-ERP.git
cd Velyra-ERP
```

### Restaurar

```bash
dotnet restore src/Velyra.slnx
```

### Compilar

```bash
dotnet build src/Velyra.slnx
```

### Configuração de conexão e credenciais

Antes de iniciar o banco ou a API, siga [Configuração local](docs/configuracao-local.md).
A conexão SQL e as senhas são fornecidas externamente.

### Autenticação local

O login usa o host da academia, por exemplo `academia-vida.localhost`, e exige
um tenant com esse slug e um usuário ativo com senha armazenada em hash. A chave
de assinatura JWT não fica no repositório. No PowerShell, antes de iniciar a API:

```powershell
$env:Jwt__SigningKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet run --project src/Velyra.Api
```

Essa chave é temporária: reiniciar com outra chave invalida os tokens emitidos.
Em produção, configure `Jwt__SigningKey` como segredo persistente, use HTTPS e
garanta que o proxy confiável preserve o host original da academia.

### Executar testes

```bash
dotnet test src/Velyra.slnx
```

---

## 📐 Qualidade

O projeto adota como princípios:

* Código organizado por responsabilidade;
* Testes automatizados;
* Integração contínua;
* Validação de persistência com banco real;
* Documentação das decisões arquiteturais;
* Evolução incremental.

---

## 📌 Status do projeto

**Velyra ERP — V1 em desenvolvimento**

A Sprint 2 foi concluída com a fundação de persistência e testes automatizados validada.

O próximo ciclo será iniciado após a revisão da documentação, arquitetura e roadmap.

### Sprint 4 — encerramento técnico

O estado verificável, critérios de aceite, resultados e bloqueios do encerramento
estão em [relatório da Sprint 4](reports/sprint-4/encerramento.md). A suíte
completa depende de Docker/Testcontainers para integração e testes de API.
Consulte também o [planejamento do MVP frontend](docs/planning/frontend-mvp.md).

---

## 👨‍💻 Autor

**Jhonata Caetano**

Desenvolvedor FullStack Jr. e estudante de Análise e Desenvolvimento de Sistemas.
