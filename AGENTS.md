# Velyra ERP — Agent Guidelines

## Projeto

Velyra ERP é uma plataforma SaaS multi-tenant para gestão de academias,
personal trainers e profissionais do esporte.

Backend desenvolvido em C# / .NET, utilizando arquitetura em camadas,
Entity Framework Core e SQL Server.

## Estrutura

- `src/Velyra.Domain`: entidades, regras e contratos de domínio.
- `src/Velyra.Application`: serviços e casos de uso.
- `src/Velyra.Persistence`: EF Core, DbContext e repositórios.
- `src/Velyra.Infrastructure`: infraestrutura e integrações.
- `src/Velyra.Api`: API HTTP, controllers, middleware e providers.
- `tests/Velyra.UnitTests`: testes unitários.
- `tests/Velyra.IntegrationTests`: testes de persistência e integração.
- `tests/Velyra.ApiTests`: testes HTTP/API.

## Regras para agentes

Antes de modificar código:

1. Inspecione a implementação existente e os testes relacionados.
2. Respeite a arquitetura e os padrões já utilizados no repositório.
3. Não invente regras de negócio, endpoints, entidades ou requisitos.
4. Não altere uma regra de negócio apenas para fazer um teste passar.
5. Preserve compatibilidade com funcionalidades existentes, salvo quando a
   alteração fizer parte explicitamente da tarefa.
6. Faça mudanças pequenas e relacionadas ao objetivo atual.
7. Não declare uma implementação concluída sem executar as validações
   relevantes.

## Multi-tenancy

Velyra é multi-tenant.

Qualquer operação sobre dados pertencentes a clientes deve considerar
isolamento entre tenants.

Mudanças envolvendo autenticação, autorização, repositories, queries,
commands ou endpoints devem ser avaliadas quanto a vazamento ou acesso
indevido entre tenants.

Nunca remova filtros ou validações de tenant apenas para fazer um teste passar.

## Testes

O projeto possui três níveis principais:

### Unit

`tests/Velyra.UnitTests`

Use para regras de domínio e serviços que possam ser validados isoladamente.

### Integration

`tests/Velyra.IntegrationTests`

Use para comportamento envolvendo EF Core, SQL Server, repositories e
persistência real.

### API

`tests/Velyra.ApiTests`

Use para contratos HTTP, status codes, autenticação/autorização e comportamento
dos endpoints.

Não duplique o mesmo cenário em vários níveis sem uma razão técnica.

## Validação

Para build:

    dotnet build src/Velyra.slnx

Para executar toda a suíte:

    dotnet test src/Velyra.slnx

Durante desenvolvimento, testes específicos podem ser executados primeiro,
mas a suíte completa deve ser considerada antes de concluir uma alteração que
possa afetar múltiplas camadas.

Testes de integração podem depender do Docker/Testcontainers. Uma falha causada
pela indisponibilidade do ambiente não deve ser confundida com falha de regra
de negócio.

## Falhas

Quando um teste falhar:

1. Identifique o teste e o comportamento esperado.
2. Identifique o comportamento obtido.
3. Determine a causa provável.
4. Determine qual camada é responsável.
5. Só então proponha ou implemente a correção.

Não enfraqueça assertions, remova testes ou altere expectativas apenas para
obter uma suíte verde.

## Segurança

Mudanças relacionadas a autenticação e autorização devem considerar:

- identidade do usuário;
- isolamento do tenant;
- armazenamento seguro de credenciais;
- validade e expiração de tokens;
- acesso não autorizado;
- exposição de informações sensíveis.

Segredos, tokens, senhas e credenciais nunca devem ser adicionados ao
repositório.

## Git

Não faça commits, push, merge, rebase ou alterações destrutivas no histórico
sem autorização explícita.

Antes de sugerir um commit, verifique o diff e os testes relevantes.

## Agente QA obrigatório

Quando a tarefa envolver criação, alteração, revisão ou execução de testes,
acione o agente personalizado `QA` definido em `.github/agents/qa.agent.md`.

Antes de considerar uma task tecnicamente concluída, acione o agente
personalizado `QA` para verificar os critérios de aceite, os testes relevantes
e possíveis regressões.

Quando uma alteração envolver autenticação, autorização ou isolamento
multi-tenant, acione o agente personalizado `QA` antes de concluir a
implementação.

## Princípio de trabalho

O objetivo do agente não é produzir a maior quantidade possível de código.

O objetivo é realizar a menor mudança correta, verificável e compatível com a
arquitetura e as regras de negócio do Velyra.