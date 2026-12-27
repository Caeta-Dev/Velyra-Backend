# Planejamento do MVP frontend

## Objetivo e escopo

Entregar uma interface web responsiva para autenticação por academia, gestão de
alunos, consulta de planos e acompanhamento financeiro. O backend permanece a
fonte das regras e do isolamento multi-tenant. O MVP não presume rotas de
dashboard, edição/exclusão de alunos, exclusão de pagamentos ou regras de cobrança
que a API não oferece.

## Contratos disponíveis

Todas as rotas abaixo exigem autenticação, exceto login e renovação.

| Fluxo | Contrato observado |
| --- | --- |
| Login | `POST /api/auth/login`; host identifica academia; corpo com `Email` e `Senha`; resposta contém `AccessToken`, `RefreshToken` e `ExpiresAt`. |
| Renovação | `POST /api/auth/refresh`; envia refresh token e usa validação de tenant pelo host. |
| Alunos | `GET /Alunos` com filtros/paginação; `POST /Alunos`; `PUT /Alunos/{id}/status` retorna 204. |
| Planos | `GET /api/planos`, `GET /api/planos/{id}`, `POST`, `PUT /{id}` e `DELETE /{id}`. |
| Pagamentos | `GET /api/pagamentos`, `GET /{id}`, `GET /inadimplentes`, `POST /api/pagamentos` e `PUT /{id}/baixa`. |

Pagamentos são registros de pagamentos feitos externamente. A API atual não
define idempotência para criação nem uma regra para duplicidade de cobranças.
Conflito 409 documentado nos testes corresponde à tentativa de baixar novamente
um pagamento já liquidado, incluindo concorrência. A interface não deve criar
uma regra adicional de unicidade.

## Navegação e telas

1. **Entrada e autenticação:** selecionar o slug da academia pelo subdomínio,
   mostrar erro de credenciais sem expor detalhes internos e encaminhar para a
   área autenticada.
2. **Alunos:** lista paginada com filtros disponíveis, cadastro e alteração de
   status. Não apresentar edição completa ou exclusão sem contrato de API.
3. **Planos:** listar, consultar, cadastrar, editar e excluir; refletir 404 para
   recurso fora do tenant e validações 400 em linguagem acessível.
4. **Financeiro:** lista de pagamentos, detalhe, inadimplentes, registro de
   pagamento recebido e baixa. Exibir 409 em baixa concorrente/repetida como
   estado já liquidado, recarregando o registro vencedor.

Não existe endpoint agregado de dashboard identificado; qualquer resumo deve
ser calculado a partir de consultas disponíveis ou aguardar contrato explícito.

## Sessão, segurança e experiência

- Usar HTTPS e preservar o host de academia até o backend.
- Manter o access token em memória; evitar persistir tokens no armazenamento
  acessível a scripts. O refresh token hoje é devolvido no corpo JSON, portanto
  renovação após recarregar a página requer decisão de sessão segura do produto.
- Limpar estado autenticado ao receber 401; tratar 403, 404, 409 e erros 5xx sem
  exibir exceções, SQL ou dados de outro tenant.
- Não confiar em filtros da interface como controle de acesso: backend e host
  validam tenant. Não reaproveitar caches entre slugs.
- Projetar estados de carregamento, vazio, erro e sucesso; suportar teclado,
  contraste, telas móveis e confirmação para exclusão de plano.

## Sequência sugerida

1. Definir stack, roteamento, design system, domínios/hosts e estratégia de
   sessão compatível com a política de segurança.
2. Implementar shell responsivo, seleção implícita de tenant por host e login.
3. Entregar alunos como primeiro fluxo vertical (consulta, cadastro, status).
4. Entregar planos com CRUD suportado.
5. Entregar pagamentos: consulta, inadimplentes, registro e baixa concorrente.
6. Adicionar testes de componentes/contratos, acessibilidade e fluxos de erro;
   validar integração com API por tenant.

## Dependências e decisões abertas

- Definir framework frontend, hospedagem e domínios/subdomínios por tenant.
- Definir estratégia de refresh token para navegador; contrato atual não usa
  cookie HttpOnly.
- Definir paginação/ordenamento e DTOs completos a partir dos tipos em
  `src/Velyra.Application/DTOs` antes de fechar formulários.
- Validar contratos com a API implantada antes de assumir comportamento de
  produção. Este documento é planejamento, não especificação de endpoints novos.
