# ADR 0002: Login no contexto da academia

## Status

Aceito para a evolução da task 4.1.

## Contexto

O Velyra atende várias academias no mesmo sistema. Cada academia poderá ter
uma identidade visual própria e uma URL própria. A implementação inicial de
autenticação busca usuários apenas por e-mail e impõe unicidade global, o que
não identifica em qual academia o login ocorre.

## Decisão

- Cada academia é um tenant com `Id`, `Nome` e `Slug` único. O slug é um único
  rótulo DNS, armazenado em letras minúsculas.
- A aplicação web e sua API são acessadas pelo mesmo host da academia. O
  domínio base é configurado por ambiente. Exemplo: para o domínio base
  `velyra.com`, o host `academia-vida.velyra.com` identifica o slug
  `academia-vida`. Em desenvolvimento, `academia-vida.localhost` pode ser usado
  com domínio base `localhost`.
- No login, o servidor resolve o tenant pelo host. O corpo da requisição
  contém e-mail e senha, sem `TenantId` ou slug. Hosts fora do domínio
  configurado, subdomínios com mais de um rótulo e slugs desconhecidos não
  selecionam um tenant.
- A consulta de usuário exige `TenantId` e e-mail. O e-mail é único dentro de
  cada tenant, permitindo o mesmo endereço em academias distintas. Consultas
  por ID também exigem `TenantId`.
- Um login malsucedido usa uma resposta genérica para não revelar se o host,
  usuário, estado da conta ou senha provocou a recusa.
- O JWT futuro deve vincular usuário e tenant resolvido. Requisições
  autenticadas deverão usar o tenant validado no token e conferir que ele
  corresponde ao contexto do host. O cliente não poderá escolher outro tenant
  por `X-Tenant-Id`.
- A infraestrutura de publicação deve encaminhar o host original ao backend
  por um proxy confiável. Cabeçalhos de host encaminhado não serão aceitos de
  origens arbitrárias.

## Entregas e limites

Esta primeira entrega cria o cadastro técnico do tenant, a resolução para o
login e corrige as consultas e a unicidade de usuários. Ela não publica ainda
um endpoint de login nem substitui `X-Tenant-Id` nos endpoints existentes.
Emissão/validação JWT, autorização HTTP, identidade visual e eventual suporte
a domínio próprio entram em entregas posteriores com seus contratos e testes.

Não há vínculo por chave estrangeira entre `Usuario` e a nova tabela de tenants
nesta migração: os usuários existentes têm `TenantId` sem cadastro
correspondente. O vínculo exigirá uma estratégia explícita de migração dos
dados existentes.

O rollback desta migração pode falhar depois que e-mails iguais forem criados
em tenants diferentes, pois recriaria o índice único global anterior.
