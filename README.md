# Fullstack Test: Investimentos <img src="coderockr.banner.svg" align="right" height="50px" />

Aplicação fullstack para gerenciar investimentos: criar, consultar, sacar e listar, com ganho composto de 0,52% ao mês e imposto sobre o ganho no saque. Solução para o [desafio da Coderockr](https://github.com/Coderockr/fullstack-test).

| Parte | Stack | Documentação |
|---|---|---|
| [`backend-fullstacktest/`](backend-fullstacktest/) | C# / .NET 11 Minimal API, EF Core, SQLite | [README do backend](backend-fullstacktest/README.md) |
| [`frontend-fullstacktest/`](frontend-fullstacktest/) | Angular 22, TypeScript | [README do frontend](frontend-fullstacktest/README.md) |

Backend e frontend são independentes: cada um é executado, testado e publicado separadamente. O frontend fala com a API apenas por HTTP, num endereço configurável.

## Como executar

Pré-requisitos: [.NET SDK 11](https://dotnet.microsoft.com/download) e [Node.js](https://nodejs.org) 22.22+, 24.15+ ou 26+.

Em um terminal, a API:

```bash
cd backend-fullstacktest
dotnet run
```

Em outro, o frontend:

```bash
cd frontend-fullstacktest
npm install
npm start
```

Abra `http://localhost:4200`. O banco SQLite é criado na primeira execução da API; não há outra instrução especial de build.

## Documentação da API

Com a API em execução:

- **Documentação interativa (Scalar):** http://localhost:5026/scalar/v1
- **Documento OpenAPI:** http://localhost:5026/openapi/v1.json

Endpoints, regras de negócio e formato de erros estão no [README do backend](backend-fullstacktest/README.md).

## Testes

```bash
cd backend-fullstacktest && dotnet test          # 109 testes: unidade, persistência e HTTP
cd frontend-fullstacktest && npm test -- --watch=false   # 60 testes de componente
```

Todo o código foi escrito em TDD: cada funcionalidade começou por um teste falhando.

## Bibliotecas

| Biblioteca | Onde | Por quê |
|---|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | backend | ORM e acesso ao SQLite |
| `Microsoft.AspNetCore.OpenApi` | backend | Geração do documento OpenAPI a partir das rotas e dos comentários XML |
| `Scalar.AspNetCore` | backend | Interface interativa para ler e testar a API |
| `xunit`, `Microsoft.AspNetCore.Mvc.Testing` | backend | Testes, incluindo a API completa em memória |
| `@angular/*`, `rxjs` | frontend | Framework, rotas, formulários e HTTP |
| `vitest`, `jsdom` | frontend | Testes de componente (runner padrão do Angular CLI) |

Os READMEs de cada parte detalham o uso de cada uma.

## Como as ferramentas foram escolhidas

- **.NET Minimal API:** pouca cerimônia para uma API de quatro rotas, com OpenAPI nativo e testes HTTP em memória pelo `WebApplicationFactory`.
- **SQLite:** um arquivo, sem servidor para instalar; quem avalia roda o projeto com `dotnet run`. Nos testes, o mesmo SQLite em memória substitui mocks.
- **Sem camada de repositório:** o `DbContext` do EF Core já cumpre esse papel; uma camada a mais só repassaria chamadas. A justificativa completa está no README do backend.
- **Angular:** estrutura completa (rotas, formulários, HTTP, testes) sem montar o ferramental à mão; signals e `rxResource` deixam o estado das telas simples.
- **Sem biblioteca de UI:** o design do Figma é enxuto, e CSS próprio com tokens do design mantém as dependências no mínimo.

## Telas

Capturas em [`screenshots/`](screenshots/):

| Lista | Novo investimento |
|---|---|
| ![Lista de investimentos](screenshots/01-lista.png) | ![Formulário de novo investimento](screenshots/02-novo-investimento.png) |

| Saque | Resultado do saque |
|---|---|
| ![Modal de saque](screenshots/03-saque.png) | ![Resultado do saque com imposto](screenshots/04-saque-resultado.png) |

| Detalhe de um investimento sacado | Lista no celular |
|---|---|
| ![Detalhe de investimento sacado](screenshots/05-detalhe-sacado.png) | ![Lista no celular](screenshots/06-lista-celular.png) |

## O que ficou de fora

- **Envio de e-mails:** o desafio diz que não é necessário, e não foi implementado.
