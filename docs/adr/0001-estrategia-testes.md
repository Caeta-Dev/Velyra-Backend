# ADR 0001: Estratégia e Padrões de Testes do Velyra ERP

## Status

Aprovado

## Contexto

O Velyra ERP precisa manter confiabilidade e segurança à medida que novas
funcionalidades são implementadas.

Como o sistema possui regras de negócio, persistência de dados e uma API HTTP,
adotaremos uma estratégia de testes automatizados que permita validar cada
camada de forma adequada, mantendo os testes rápidos e confiáveis.

A estratégia também deve permitir que novas funcionalidades sejam desenvolvidas
já acompanhadas de seus respectivos testes, evitando que a validação seja
tratada como uma etapa posterior à implementação.

## Decisão

### 1. Pirâmide de Testes

Adotaremos a Pirâmide de Testes como referência para distribuir os testes entre
as diferentes camadas do sistema.

A prioridade será:

- **Testes Unitários:** maior quantidade, focados em regras de negócio e
  componentes que possam ser testados de forma isolada.
- **Testes de Integração:** validação da interação entre aplicação,
  persistência e infraestrutura.
- **Testes de API:** validação dos contratos HTTP e do comportamento das
  principais rotas da aplicação.

A proporção entre os tipos de teste não será tratada como uma regra rígida.
A distribuição deverá acompanhar o risco e a complexidade de cada
funcionalidade.

---

### 2. Padrão AAA

Os testes deverão seguir o padrão:

- **Arrange:** preparação do cenário.
- **Act:** execução da operação sob teste.
- **Assert:** validação do resultado.

Exemplo:

```csharp
[Fact]
public void Aluno_InstanciarNovo_DeveTerValoresPadraoCorretos()
{
    // Arrange
    // Preparação do cenário

    // Act
    var aluno = new Aluno();

    // Assert
    Assert.NotNull(aluno);
}