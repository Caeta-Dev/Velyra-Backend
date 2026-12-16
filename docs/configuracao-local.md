# Configuração local

Execute os comandos na raiz do repositório. Credenciais não devem ser colocadas
em arquivos versionados. As variáveis abaixo valem apenas para o terminal atual.

## SQL Server no Docker

No PowerShell, informe a senha sem mostrá-la no terminal:

```powershell
$senhaSql = Read-Host 'Senha SA do SQL Server' -AsSecureString
$env:MSSQL_SA_PASSWORD = [System.Net.NetworkCredential]::new('', $senhaSql).Password
docker compose up -d database
```

O Compose recusa iniciar sem `MSSQL_SA_PASSWORD`. Use uma senha que atenda à
política do SQL Server. Em um volume existente, informe a senha atual: mudar
essa variável ou recriar o container não troca a senha armazenada no banco.
Não apague o volume para trocar uma credencial.

## API

O ASP.NET Core lê `ConnectionStrings__DefaultConnection` do ambiente. Informe
a conexão completa usada pelo SQL Server, sem gravá-la no `appsettings`:

```powershell
$conexaoApi = Read-Host 'Conexão SQL da API' -AsSecureString
$env:ConnectionStrings__DefaultConnection = [System.Net.NetworkCredential]::new('', $conexaoApi).Password
$env:Jwt__SigningKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
dotnet run --project src/Velyra.Api
```

A estrutura da conexão é `Server=<servidor>,<porta>;Database=<banco>;User Id=<usuario>;Password=<senha>;Encrypt=True;TrustServerCertificate=True;`.
Substitua os campos ao informar a conexão. `TrustServerCertificate=True` é
apropriado ao banco local de desenvolvimento; em produção, use um certificado
confiável e validação de certificado.

O login exige um tenant cadastrado e um usuário ativo com senha em hash.
Em desenvolvimento, o host é `<slug>.localhost`. Fora de desenvolvimento,
configure também `TenantRouting__BaseDomain` com o domínio do ambiente.
A chave JWT gerada acima é temporária; em produção, use um segredo persistente.

## Importador de sementes

O importador usa `pyodbc` e exige `VELYRA_SEED_CONNECTION_STRING`, uma conexão
ODBC completa. Ela é diferente da conexão ADO.NET usada pela API:

```powershell
$conexaoSeeds = Read-Host 'Conexão ODBC do importador' -AsSecureString
$env:VELYRA_SEED_CONNECTION_STRING = [System.Net.NetworkCredential]::new('', $conexaoSeeds).Password
```

A estrutura é `DRIVER={ODBC Driver 18 for SQL Server};SERVER=<servidor>,<porta>;DATABASE=<banco>;UID=<usuario>;PWD={<senha>};Encrypt=yes;TrustServerCertificate=yes;`.
Use o nome do driver instalado e as regras de escape de valores ODBC.
Sem a variável, o importador encerra antes de acessar o banco. Erros de conexão
não exibem a conexão nem a exceção original.

**Limitação existente:** o importador ainda contém consultas sem tenant e
inserções de planos sem `TenantId`, incompatíveis com o modelo atual.
A externalização da conexão não corrige essa limitação. Não execute a carga
em um banco com dados reais antes de corrigir e validar o isolamento por tenant.

## Credenciais já expostas

Remover valores dos arquivos atuais não os remove do histórico do Git.
Substitua as senhas expostas que ainda estiverem em uso e atualize a configuração
externa dos consumidores. Essa troca deve ser coordenada com os acessos ao banco.
Não há rotação automática, alteração do histórico ou exclusão de volumes nesta mudança.
