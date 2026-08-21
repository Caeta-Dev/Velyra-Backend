# ADR 0001: Estratégia e Padrões de Testes do Velyra ERP

## Status
Aprovado

## Contexto
Para garantir a confiabilidade, manutenibilidade e velocidade de entrega do Velyra ERP, faz-se necessário padronizar a abordagem de testes automatizados do projeto. A falta de padrões claros pode levar a testes acoplados, lentos e difíceis de manter.

## Decisão

### 1. Pirâmide de Testes
Adotaremos a Pirâmide de Testes clássica para equilibrar custo de desenvolvimento, velocidade de execução e confiança:
*   **Testes Unitários (70%)**: Foco na lógica de negócio (Domínio, Entidades, Application Services). Executados em memória e isolados de dependências externas.
*   **Testes de Integração (20%)**: Validação de interações entre componentes e infraestrutura (Repositórios, Persistência, integrações externas).
*   **Testes de API / E2E (10%)**: Validação das rotas de entrada e fluxos de ponta a ponta simulando chamadas HTTP utilizando `WebApplicationFactory`.

---

### 2. Padrão AAA (Arrange, Act, Assert)
Todos os métodos de teste devem seguir e explicitar visualmente a estrutura AAA por meio de comentários de linha para facilitar a legibilidade:

```csharp
[Fact]
public void ImportarPlanilha_ComDadosValidos_DeveImportarComSucesso()
{
    // Arrange (Preparar o cenário)
    var service = new ImportacaoFinanceiraService();
    var dadosValidos = ObterDadosValidos();

    // Act (Executar a ação principal)
    var result = service.ImportarPlanilha(dadosValidos);

    // Assert (Verificar as expectativas)
    Assert.True(result.Success);
}
```

---

### 3. Nomenclatura dos Testes
Para garantir clareza no propósito do teste e facilitar a leitura em relatórios de execução, utilizaremos o seguinte padrão de nomenclatura em português:

`MetodoSobTeste_CenarioOuCondicao_ComportamentoEsperado`

Exemplos:
*   `ImportarPlanilha_ComDadosValidos_DeveImportarComSucesso`
*   `ImportarPlanilha_AlunoNaoExistente_DeveRetornarErroDeValidacao`

---

### 4. Ferramentas e Bibliotecas de Suporte
Para melhorar a produtividade e robustez do ecossistema de testes, padronizamos o uso das seguintes ferramentas:

*   **xUnit**: Framework de testes padrão do projeto.
*   **FluentAssertions**: Utilizado para realizar asserções expressivas e legíveis por meio de métodos de extensão (ex: `.Should().BeTrue()`).
*   **NSubstitute**: Framework padrão de isolamento (Mocking) para simular comportamentos de serviços de infraestrutura e contratos externos nos testes de unidade.
*   **Testcontainers (SQL Server)**: Utilizado para subir contêineres reais de banco de dados SQL Server durante a execução de testes de integração, garantindo que os testes de repositórios utilizem o comportamento real do SGBD de produção.

---

### 5. Estrutura dos Projetos de Testes
Os testes serão distribuídos em projetos separados sob o diretório `tests/` para otimizar builds, CI/CD e gerenciamento de dependências:

*   `tests/Velyra.UnitTests`: Projetos voltados para testes isolados rápidos. Depende de `Velyra.Domain` e `Velyra.Application`.
*   `tests/Velyra.IntegrationTests`: Projetos para testes de repositórios e serviços de infraestrutura externa. Depende de `Velyra.Persistence` e `Velyra.Infrastructure`.
*   `tests/Velyra.ApiTests`: Testes de endpoints HTTP. Depende de `Velyra.Api`.

---

### 6. Estratégias por Tipo de Teste

#### Testes Unitários
*   **Isolamento**: Nenhuma chamada de rede, disco ou banco de dados é permitida.
*   **Mocks**: Utilização de `NSubstitute` para simular dependências.
*   **Performance**: Devem rodar em poucos milissegundos.

#### Testes de Integração
*   **Banco de Dados**: Utilização de EF Core com provedores em memória (para testes leves) ou banco SQL Server isolado via **Testcontainers** (para testes pesados e de concorrência/comportamento real).
*   **Estado Limpo**: Cada execução de teste deve limpar ou recriar sua base para evitar interferência.

#### Testes de API
*   **WebApplicationFactory**: Subir a aplicação em memória (`TestServer`) para disparar requisições reais via `HttpClient` contra as rotas da API.

---

### 7. Segurança de Dependências (Verificação de Vulnerabilidades)
*   **Inspeção Contínua**: Adotamos como critério de aceitação de build local e pipeline de integração contínua (CI) a execução do utilitário de segurança do .NET:
    ```bash
    dotnet list package --vulnerable --include-transitive
    ```
*   Qualquer vulnerabilidade reportada com severidade crítica/alta deve travar o build e disparar uma ação imediata de atualização do pacote afetado.

---

### 8. Meta Inicial de Cobertura
*   **Meta Inicial**: Mínimo de **70% de cobertura de código** nos projetos de Core (`Velyra.Domain`, `Velyra.Application` e `Velyra.Shared`).

## Consequências
*   Melhor organização do código de testes, facilitando a manutenção e adição de novos testes.
*   Confiabilidade na escrita das asserções e simulação de dependências usando ferramentas modernas.
*   Testes de banco de dados realistas no ambiente local e no CI com Testcontainers.
*   Mitigação precoce de brechas de segurança através de escaneamento de pacotes integrado.
