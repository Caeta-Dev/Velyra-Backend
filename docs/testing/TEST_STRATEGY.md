# Velyra ERP — Estratégia de Testes

## Objetivo

Esta estratégia define como o Velyra valida comportamento, regras de negócio,
persistência, contratos HTTP, segurança e isolamento multi-tenant.

O objetivo não é maximizar quantidade de testes ou cobertura artificialmente.

Cada teste deve proteger um comportamento relevante do sistema na camada
mais adequada.

---

## Pirâmide de Testes

O Velyra utiliza três níveis principais:

1. Testes Unitários
2. Testes de Integração
3. Testes de API

A maior parte das regras isoláveis deve ser validada em testes unitários.
Integração e API são utilizados quando o comportamento depende de componentes
reais ou da aplicação integrada.

---

## 1. Testes Unitários

Local:

`tests/Velyra.UnitTests`

### Responsabilidade

Validar comportamento isolado de:

- entidades;
- regras de domínio;
- services;
- validações;
- decisões de negócio.

Dependências externas devem ser substituídas quando necessário.

### Exemplos

- rejeitar dados inválidos;
- impedir duplicidade através de comportamento do service;
- atribuir corretamente dados necessários a uma entidade;
- decidir quando uma operação pode ou não acontecer.

### Não pertence aqui

- comportamento real do SQL Server;
- configuração do EF Core;
- migrations;
- serialização HTTP;
- status codes;
- middleware;
- autenticação HTTP completa.

---

## 2. Testes de Integração

Local:

`tests/Velyra.IntegrationTests`

### Responsabilidade

Validar integração real entre componentes, principalmente:

- Entity Framework Core;
- SQL Server;
- repositories;
- relacionamentos;
- constraints;
- índices;
- persistência;
- isolamento de tenant na camada de dados.

O projeto utiliza infraestrutura real de banco para estes testes quando
necessário, incluindo Testcontainers.

### Exemplos

- salvar e recuperar uma entidade;
- validar índice único;
- validar relacionamento entre entidades;
- confirmar filtros por TenantId;
- impedir acesso aos registros pertencentes a outro tenant.

### Regra importante

Quando o teste depende de Testcontainers, Docker precisa estar disponível.

Falha de infraestrutura deve ser diferenciada de falha funcional.

---

## 3. Testes de API

Local:

`tests/Velyra.ApiTests`

### Responsabilidade

Validar o comportamento observável da API:

- rotas;
- contratos HTTP;
- request/response;
- status codes;
- validação de entrada;
- autenticação;
- autorização;
- middleware;
- isolamento multi-tenant observável pela API.

### Exemplos

- endpoint retorna 200 para operação válida;
- entrada inválida retorna erro apropriado;
- recurso inexistente retorna resposta apropriada;
- requisição sem autenticação é recusada;
- usuário autenticado não acessa dados de outro tenant.

Testes de API não devem conhecer detalhes internos desnecessários da
implementação.

---

## Multi-tenancy

Isolamento de tenant é requisito transversal do Velyra.

Funcionalidades que manipulam dados pertencentes a tenants devem possuir
testes de isolamento na camada adequada.

Sempre que relevante, considere pelo menos:

- acesso aos próprios dados;
- tentativa de acesso a dados de outro tenant;
- criação vinculada ao tenant correto;
- atualização sem atravessar fronteiras de tenant;
- exclusão sem atravessar fronteiras de tenant.

Um teste não deve contornar o mecanismo de isolamento apenas para facilitar
sua configuração.

---

## Autenticação e Segurança

Funcionalidades de autenticação devem ser testadas nas camadas adequadas.

Possíveis comportamentos a validar, quando fizerem parte dos requisitos da
funcionalidade:

- credenciais válidas;
- credenciais inválidas;
- usuário inexistente;
- usuário inativo;
- geração de token;
- validade e expiração;
- refresh token;
- token inválido;
- token revogado;
- acesso sem autenticação;
- acesso a recurso protegido;
- isolamento de tenant após autenticação.

Esta lista não cria requisitos automaticamente.

Somente comportamentos pertencentes ao escopo definido da funcionalidade
devem ser implementados.

Dados sensíveis não devem aparecer em logs, mensagens de erro ou resultados
de testes.

---

## Organização dos Testes

Nomes de testes devem descrever comportamento.

Preferir a convenção já utilizada no projeto. Antes de adicionar uma nova
convenção, analisar os testes existentes.

Cada teste deve possuir uma razão clara para existir.

Evitar:

- testes duplicados;
- assertions sem valor comportamental;
- dependência desnecessária entre testes;
- sleeps arbitrários;
- testes dependentes da ordem de execução;
- alteração de produção exclusivamente para satisfazer um teste incorreto.

---

## Fluxo de Validação de uma Task

Ao validar uma implementação:

1. Ler o critério de aceite.
2. Identificar regras de negócio envolvidas.
3. Identificar riscos técnicos.
4. Verificar testes existentes.
5. Determinar quais cenários ainda não estão protegidos.
6. Executar testes diretamente relacionados.
7. Corrigir falhas pela causa raiz.
8. Executar build.
9. Executar a suíte necessária.
10. Registrar qualquer risco ou lacuna restante.

---

## Comandos

Build completo:

    dotnet build src/Velyra.slnx

Suíte completa:

    dotnet test src/Velyra.slnx

Projeto de testes unitários:

    dotnet test tests/Velyra.UnitTests/Velyra.UnitTests.csproj

Projeto de integração:

    dotnet test tests/Velyra.IntegrationTests/Velyra.IntegrationTests.csproj

Projeto de API:

    dotnet test tests/Velyra.ApiTests/Velyra.ApiTests.csproj

Filtros podem ser utilizados durante o desenvolvimento para acelerar o ciclo
de feedback.

A validação final deve considerar o impacto da alteração sobre o restante da
solução.

---

## Critério de Falha

Quando um teste falhar, registrar:

- teste;
- comportamento esperado;
- comportamento observado;
- provável causa;
- camada responsável;
- correção proposta.

Uma suíte verde obtida removendo testes relevantes, enfraquecendo assertions
ou ignorando falhas não representa sucesso.

---

## Definition of Done de Qualidade

Uma implementação pode ser considerada tecnicamente validada quando:

- atende aos critérios de aceite aplicáveis;
- testes necessários existem;
- testes relevantes passam;
- build passa;
- não foi identificado vazamento entre tenants;
- não existem falhas conhecidas sendo mascaradas;
- riscos restantes estão explicitamente documentados.

A aprovação funcional da task continua dependendo dos critérios definidos
para a própria funcionalidade.