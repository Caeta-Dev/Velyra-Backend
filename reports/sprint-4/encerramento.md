# Velyra ERP — encerramento técnico da Sprint 4

**Data:** 2026-12-23  
**Estado:** validação parcial; quality gate geral bloqueado por ambiente e falhas registradas.  
**Git:** nenhuma operação Git foi executada.

## Resumo

Os testes unitários passaram (46/46), os testes isolados do handler global
passaram (6/6) e os testes do Test Reporter passaram (35/35). Build da solução
passou sem avisos/erros na validação registrada; build do Test Reporter também
passou. A auditoria NuGet com fontes atuais não encontrou pacotes vulneráveis
nos nove projetos da solução nem no projeto de testes do reporter.

A suíte de integração registrou 30 falhas de inicialização por Docker/Testcontainers
indisponível. A suíte API registrou 34 falhas e 20 aprovações; a maioria das
falhas decorre da mesma indisponibilidade. O caso Home também falha ao inicializar
o logger Windows EventLog com acesso negado. Como esses testes falharam, o
quality gate gerado não é verde e os critérios de integração/API não podem ser
considerados validados nesta máquina.

## Critérios de aceite e evidências

| Área | Estado | Evidência/observação |
| --- | --- | --- |
| 4.5 registro e valores inválidos | Testes implementados; unitários aprovados | `PagamentoServiceTsts.cs`: criação válida, valores zero/negativos, aluno e vencimento inválidos. 46/46 unitários. |
| 4.5 duplicidade/baixa | Cobertura unitária aprovada; integração bloqueada | Service já cobre pagamento liquidado e agora cobre falha de atualização condicional; API existente cobre repetição e concorrência, mas execução depende de Docker. |
| 4.5 associação pagamento/aluno/tenant | Testes existentes; validação de integração/API bloqueada | API existente testa aluno de outro tenant e escopo de consulta; repository integra SQL real. Ver `PagamentosApiTests.cs` e `PagamentoRepositoryTests.cs`. |
| 4.5 consulta | Implementado e coberto previamente; execução API bloqueada | GET, tenant e inadimplentes em `PagamentosApiTests.cs`; filtros/persistência em `PagamentoRepositoryTests.cs`. |
| Atualização condicional SQL Server | Novos cenários adicionados, não executados | `PagamentoRepositoryTests.cs` valida sucesso, tenant externo e liquidação concorrente anterior; requer SQL Server Testcontainer. |
| 4.3 endpoints de pagamento | Código e cenários presentes; execução parcial | `PagamentosController.cs`, `PagamentosApiTests.cs`; repetição 409 e concorrência 200/409 já têm cenários. |
| 4.4 isolamento multi-tenant | Cobertura existente ampla; execução de integração/API bloqueada | `AlunosApiTests.cs`, `PlanosApiTests.cs`, `PagamentosApiTests.cs`, `UsuarioRepositoryTests.cs`, `AuthApiTests.cs`; consultas e mutações usam escopo de tenant. |
| 4.6 erros e logging | Handler atualizado; 6/6 testes diretos aprovados | `GlobalExceptionHandler.cs` retorna traceId e log estruturado com status, traceId e tipo; não inclui mensagem/exceção. `GlobalExceptionHandlerTests.cs`. |
| NuGet | Aprovado pela auditoria atual | `dotnet list ... --vulnerable --include-transitive`: sem vulneráveis nos projetos auditados. |

Não foi adicionada regra de unicidade de pagamento ou idempotência para criação:
os critérios e domínio consultados não definem essa regra. “Duplicidade” foi
tratada como repetição/concorrência de baixa, conforme contrato atual.

## Alterações nesta etapa

- `tests/Velyra.UnitTests/PagamentoServiceTsts.cs`: casos ausentes de IDs/datas
  inválidos, método de baixa vazio e falha da atualização condicional.
- `tests/Velyra.IntegrationTests/Persistence/PagamentoRepositoryTests.cs`:
  três cenários de `TryBaixarAsync` contra SQL Server real.
- `src/Velyra.Api/Middleware/GlobalExceptionHandler.cs`: traceId em ProblemDetails
  e logging estruturado seguro por nível/status.
- `tests/Velyra.ApiTests/GlobalExceptionHandlerTests.cs`: contrato, traceId,
  níveis de log e ausência de segredo nos logs/resposta.
- `docs/planning/frontend-mvp.md`, `README.md` e este relatório.
- Evidências de execução em `reports/sprint-4/evidence/`.

### Dependências NuGet

| Arquivo | Antes | Depois | Motivo |
| --- | --- | --- | --- |
| `src/Velyra.Application/Velyra.Application.csproj` e `src/Velyra.Shared/Velyra.Shared.csproj` | referência direta `System.Security.Cryptography.Pkcs 11.0.0-rc.2.26504.105` | removida | eliminar referências pré-release não necessárias. |
| `src/Velyra.Persistence/Velyra.Persistence.csproj` | transitiva `System.Security.Cryptography.Pkcs 9.0.4` | referência explícita `10.0.16` | resolver versão transitiva vulnerável por dependências SqlClient/EF. |
| `src/Velyra.Infrastructure/Velyra.Infrastructure.csproj` | `Microsoft.Extensions.Identity.Core 10.0.0` | `10.0.16` | versão corrigida compatível com target net10. |
| `src/Velyra.Api/Velyra.Api.csproj` | `Microsoft.Bcl.Cryptography 10.0.2` transitiva | referência explícita `10.0.16` | versão corrigida net10 no grafo de identidade/JWT. |

Advisories que motivaram a elevação conforme a auditoria NuGet registrada:
Pkcs `9.0.4` (GHSA-2fmv-rv2c-59x7, GHSA-846f-f764-76mx; corrigido em net10 a
partir de 10.0.13), Identity.Core `10.0.0` (GHSA-47j5-f64q-w7xc,
GHSA-fq9x-gv3c-8fxr) e Bcl.Cryptography `10.0.2` (GHSA-jhxf-6qff-p2jg).
Estado após restore/auditoria atual: nenhum pacote vulnerável reportado. Não se
desabilitaram NU190x nem auditoria. Fonte NuGet observada: `api.nuget.org/v3/index.json`.

## Resultados de validação

| Validação | Resultado |
| --- | --- |
| Build solução | Sucesso, 0 avisos e 0 erros (execução registrada anteriormente nesta etapa). |
| Unit | 46 aprovados, 0 falhas; TRX e cobertura em `evidence/coverage/unit/`. |
| Handler global | 6 aprovados, 0 falhas; `evidence/handler/global-exception-handler.trx`. |
| Integração | 30 falhas na inicialização por Docker/Testcontainers; nenhum aprovado. `evidence/quality-gate/integration/integration.trx`. |
| API | 20 aprovados, 34 falhas. Docker indisponível na maioria; `HomeApiTests` também reportou acesso negado ao Windows EventLog. `evidence/quality-gate/api/api.trx`. |
| Test Reporter | 35 aprovados, 0 falhas; `evidence/quality-gate/reporter-tests/reporter-tests.trx`. |
| Vulnerabilidades NuGet | Nenhuma reportada para os projetos listados na auditoria. |
| Quality gate agregado | BLOCKED; `evidence/quality-gate.html`. Registra 66 aprovados/64 falhas das suítes Unit/Integration/API, não representa os testes direcionados adicionais. |

O collector de cobertura foi executado para Unit; artefato Cobertura fica no
subdiretório de resultados indicado em `evidence/coverage/unit/`. Não se declara
percentual global porque a execução completa de API/integração foi bloqueada.

## Riscos e impedimentos

1. Docker daemon ausente ou indisponível impede confirmar SQL Server/Testcontainers,
   isolamento multi-tenant HTTP e SQL condicional em execução real.
2. O provedor EventLog no ambiente Windows negou acesso no teste Home. A falha
   permanece reportada, sem desabilitar logging ou alterar configuração do host.
3. A suíte API tem 34 falhas; embora a maioria seja inicialização Docker, não se
   deve declarar a suíte aprovada até repetir em ambiente compatível e investigar
   qualquer falha residual.
4. O frontend ainda depende de decisões sobre stack/domínio e armazenamento seguro
   do refresh token; hoje ele é retornado em JSON.

## Próximos passos priorizados

1. Rodar integração e API em runner com Docker/Testcontainers funcional; revisar
   cada falha residual, inclusive Home/EventLog. (2–4 h)
2. Obter revisão adversarial QA e fechar ressalvas dos critérios 4.3–4.6. (1–2 h)
3. Confirmar os três cenários SQL novos contra SQL Server real e anexar TRX. (1–2 h)
4. Resolver decisão de sessão/refresh token e contratos DTO com responsáveis do
   produto antes do MVP frontend. (2–4 h de definição)
5. Em seguida, detalhar MVP frontend por fluxo e iniciar implementação em tarefa
   própria. (estimativa inicial 3–5 dias, sujeita à stack escolhida)

## Parecer QA

**APROVADO COM RESSALVAS para implementação e desenho de cobertura inspecionados;
Sprint 4 permanece PARCIAL/BLOCKED.** QA confirmou que os cenários financeiros
novos são adequados, que o handler não registra exceção/mensagem sensível e que
as referências multi-tenant são coerentes com os testes/código inspecionados.
Não houve defeito funcional confirmado na revisão estática. Os fluxos SQL/API
não tiveram execução válida por indisponibilidade Docker; isso impede atestar
4.3/4.4/4.5 em runtime. A suíte Home também deve ser investigada por acesso
negado ao EventLog.

Lacunas menores anotadas pelo QA no handler: faltam casos diretos para
`InvalidRefreshTokenException`, `InvalidOperationException` e
`CpfDuplicateException`; os testes verificam a mensagem formatada, mas não
assertam as chaves de estado estruturado do log. Não são bloqueios para os
critérios diretos cobertos, mas são melhorias de cobertura. Red Team dedicado
não está disponível no workspace; revisão adversarial foi feita pelo QA.

## Agrupamento sugerido para revisão futura

- Testes financeiros: unitários e integração do repository.
- Handler global: middleware e testes de API diretos.
- Documentação de encerramento e planejamento frontend.

Não foi criado commit, nem executada qualquer operação Git.
