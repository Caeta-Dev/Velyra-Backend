# Registro de Descobertas e Correções (via Testes)

Este arquivo funciona como um diário de manutenção do projeto **Velyra ERP**, registrando problemas (bugs, vulnerabilidades de segurança, gargalos de performance) identificados durante a execução, escrita ou automação de testes, e como foram corrigidos.

---

## [2026-08-21] Vulnerabilidade de Segurança no Pacote Microsoft.OpenApi

### 1. Descoberta
Durante a execução de testes automatizados (`dotnet test`) com a nova estrutura de projetos, o compilador do .NET emitiu avisos de alta severidade sobre dependências vulneráveis:

*   **Identificador**: `warning NU1903` / [GHSA-v5pm-xwqc-g5wc](https://github.com/advisories/GHSA-v5pm-xwqc-g5wc) (CVE-2026-49451)
*   **Biblioteca**: `Microsoft.OpenApi` v2.0.0 (trazida transitivamente por `Microsoft.AspNetCore.OpenApi` e `Microsoft.AspNetCore.Mvc.Testing`).
*   **Problema**: Vulnerabilidade de estouro de pilha (Stack Overflow) devido a recursão não controlada ao analisar esquemas OpenAPI com referências circulares de forma não confiável, podendo causar negação de serviço (DoS).

### 2. Impacto
*   **Escopo**: Afetava o ambiente de Testes (`Velyra.ApiTests`) e a API em produção (`Velyra.Api`).
*   **Severidade**: Alta.

### 3. Ações de Correção
Adicionamos uma referência explícita e direta à versão corrigida (`2.7.5` ou superior) nos arquivos de projeto:
*   [Velyra.Api.csproj](file:///d:/PROJETOS/Velyra-ERP/src/Velyra.Api/Velyra.Api.csproj)
*   [Velyra.ApiTests.csproj](file:///d:/PROJETOS/Velyra-ERP/tests/Velyra.ApiTests/Velyra.ApiTests.csproj)

### 4. Validação
A compilação e a execução do comando `dotnet test` foram finalizadas com sucesso, sem qualquer warning ou erro de segurança apontado pelo analisador de pacotes do .NET.

---

## [2026-08-21] Vulnerabilidade de Segurança no Pacote SSH.NET

### 1. Descoberta
Durante a execução de inspeção de vulnerabilidades (`dotnet list package --vulnerable --include-transitive`) após adicionar a dependência do **Testcontainers**, o analisador reportou uma vulnerabilidade de severidade alta:

*   **Identificador**: [GHSA-q939-rpr3-3284](https://github.com/advisories/GHSA-q939-rpr3-3284) (CVE-2026-48798)
*   **Biblioteca**: `SSH.NET` v2024.1.0 (trazida transitivamente pelo `Testcontainers.MsSql`).
*   **Problema**: Vulnerabilidade de travessia de diretório (Directory Traversal) no método `ScpClient.Download`. Servidores remotos maliciosos podiam injetar sequências de caminhos para sobrescrever arquivos sensíveis fora do diretório de destino local (risco de RCE).

### 2. Impacto
*   **Escopo**: Afetava o ambiente de Testes de Integração (`Velyra.IntegrationTests`) através do Testcontainers.
*   **Severidade**: Alta.

### 3. Ações de Correção
Adicionamos uma referência direta à versão segura `SSH.NET` (`2026.0.0`) no projeto de testes de integração:
*   [Velyra.IntegrationTests.csproj](file:///d:/PROJETOS/Velyra-ERP/tests/Velyra.IntegrationTests/Velyra.IntegrationTests.csproj)

### 4. Validação
A verificação foi executada novamente via terminal com sucesso:
```bash
dotnet list src/Velyra.slnx package --vulnerable --include-transitive
```
O resultado confirmou que **nenhum projeto possui pacotes vulneráveis**.

