# Investments API (backend)

API REST para criar, consultar, sacar e listar investimentos, construída com **C# / .NET 11 (Minimal API)** e **SQLite**.

## Como executar

Pré-requisito: [.NET SDK 11](https://dotnet.microsoft.com/download).

```bash
cd backend-fullstacktest
dotnet run
```

A API sobe em `http://localhost:5026`. O banco SQLite (`investments.db`) é criado automaticamente na primeira execução.

| O quê | Onde |
|---|---|
| Documentação interativa (Scalar) | http://localhost:5026/scalar/v1 |
| Documento OpenAPI | http://localhost:5026/openapi/v1.json |
| Exemplos de requisições | [`backend-fullstacktest.http`](backend-fullstacktest.http) (VS Code com REST Client, Visual Studio ou Rider) |

## Como testar

```bash
cd backend-fullstacktest
dotnet test
```

- `backend-fullstacktest.Tests/Unit`: regras puras (cálculo de ganho, imposto e validações da entidade).
- `backend-fullstacktest.Tests/Integration`: persistência e service contra SQLite em memória, e a API completa via HTTP (`WebApplicationFactory`).

O desenvolvimento foi feito em TDD: cada funcionalidade começou por um teste falhando.

## Endpoints

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| `POST` | `/investments` | Cria um investimento (`owner`, `creationDate`, `amount`) | 201, 400 |
| `GET` | `/investments/{id}` | Consulta valor inicial, ganhos e saldo esperado | 200, 404 |
| `POST` | `/investments/{id}/withdrawal` | Saca o valor total na data informada (`withdrawalDate`) | 200, 400, 404, 409 |
| `GET` | `/investments?owner=&from=&to=&page=1&pageSize=10` | Lista paginada; filtros opcionais por dono e por período da data de criação (`from`/`to` em `yyyy-MM-dd`, inclusos). Retorna também `totalBalance`: soma do saldo dos investimentos ativos do filtro, de todas as páginas | 200, 400 |

Erros seguem o padrão **ProblemDetails** (RFC 9457), com `title` e `detail` em português:

```json
{ "title": "Investimento já sacado", "status": 409, "detail": "O investimento ... já foi sacado." }
```

## Regras de negócio

- **Criação**: data de criação hoje ou no passado; valor maior que zero, com no máximo 2 casas decimais (centavos).
- **Ganho**: 0,52% ao mês, composto, pago no mesmo dia da criação. Só contam meses completos. Se o dia não existe no mês (ex.: 31), o pagamento cai no último dia do mês.
- **Saldo esperado**: valor investido + ganhos até hoje; se já sacado, até a data do saque.
- **Saque**: sempre o valor total (sem saque parcial), uma única vez, com data entre a criação e hoje.
- **Imposto**: só sobre o ganho, pela idade do investimento na data do saque: menos de 1 ano 22,5%; de 1 a 2 anos (inclusive) 18,5%; mais de 2 anos 15%.
- Valores calculados em `decimal` e arredondados para centavos (meio para cima).

## Arquitetura

Camadas, em um único projeto:

```
Endpoints/   rotas HTTP (papel dos controllers): recebem a requisição e chamam o service
Services/    regras de negócio: InvestmentService, GainCalculator, TaxCalculator
Data/        AppDbContext (EF Core + SQLite)
Entities/    Investment, com suas validações
Contracts/   formatos de entrada e saída da API
Exceptions/  exceções de domínio e a conversão delas em ProblemDetails
```

**Por que não há camada de repositório:** o `DbContext` do EF Core já é um repositório (`DbSet`) com unidade de trabalho (`SaveChangesAsync`). Um repositório por cima dele apenas repassaria chamadas. O service usa o `AppDbContext` diretamente e é testado contra um SQLite real em memória, sem mocks.

**Data de "hoje":** vem de `TimeProvider` (nativo do .NET), substituído por um relógio fixo nos testes.

## Bibliotecas

| Biblioteca | Por quê |
|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | ORM e acesso ao SQLite |
| `Microsoft.AspNetCore.OpenApi` | Geração do documento OpenAPI (inclui os comentários XML) |
| `Scalar.AspNetCore` | Interface interativa da documentação sobre o OpenAPI |
| `xunit` | Framework de testes |
| `Microsoft.AspNetCore.Mvc.Testing` | Sobe a API em memória para os testes HTTP |
