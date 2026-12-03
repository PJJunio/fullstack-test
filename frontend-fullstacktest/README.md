# Investimentos (frontend)

Interface para listar, criar, detalhar e sacar investimentos, construída com **Angular 22 + TypeScript**. Consome a [API do backend](../backend-fullstacktest/README.md).

## Como executar

Pré-requisitos: [Node.js](https://nodejs.org) 22.22+, 24.15+ ou 26+ e a API em execução em `http://localhost:5026`.

```bash
cd frontend-fullstacktest
npm install
npm start
```

A aplicação abre em `http://localhost:4200`.

### Endereço da API

O endereço fica em `src/environments/environment.ts` (build de produção) e `environment.development.ts` (`ng serve`). O Angular troca um arquivo pelo outro durante a build: não há `.env` em tempo de execução, porque o código roda no navegador.

O backend libera a origem do frontend por CORS em `Cors:AllowedOrigins` (`appsettings.json`). Se o frontend for servido em outro endereço, inclua-o lá.

### Build de produção

```bash
npm run build
```

A saída fica em `dist/frontend-fullstacktest/browser`: arquivos estáticos que podem ser servidos por qualquer servidor web, independentemente da API.

## Como testar

```bash
npm test -- --watch=false
```

Testes de componente com Vitest e o `HttpTestingController` do Angular: as requisições à API são verificadas (URL, parâmetros, corpo) e respondidas no próprio teste. O desenvolvimento foi feito em TDD.

## Telas

| Rota | Tela |
|---|---|
| `/` | Lista paginada com saldo total, filtros por período e por dono, ações "Ver" e "Sacar" |
| `/investimentos/novo` | Formulário de criação |
| `/investimentos/:id` | Detalhe: valor investido, ganhos, saldo e, se sacado, o saque com imposto e valor líquido |

O saque é um modal (sugestão do comentário no Figma), aberto pela lista ou pelo detalhe. Depois de sacar, ele mostra o valor bruto, o imposto e o valor líquido.

## Organização

```
src/app/
  layout/                 cabeçalho
  investments/
    investments-api.ts    cliente HTTP da API
    investment.models.ts  tipos dos dados da API
    api-error.ts          mensagem de erro a partir do ProblemDetails da API
    local-date.ts         data de hoje no fuso local e validador de data futura
    investment-list/      lista
    investment-create/    formulário de criação
    investment-detail/    detalhe
    withdraw-dialog/      modal de saque
src/styles.scss           tokens de design (cores, raios) e componentes base: card, botão, campo, etiqueta
```

Decisões:

- **Componentes standalone, zoneless e signals:** o padrão atual do Angular. O carregamento da lista e do detalhe usa `rxResource`, que cancela a requisição anterior quando um filtro muda.
- **Sem biblioteca de UI:** o layout do Figma é simples; os estilos ficam em CSS próprio com tokens extraídos do design.
- **Formatação em pt-BR:** `LOCALE_ID` `pt-BR` e moeda `BRL`, com os pipes do Angular (`currency`, `date`, `percent`).
- **Os cálculos ficam na API:** o frontend só exibe ganhos, imposto e saldos devolvidos por ela.
- **Acessibilidade:** rótulos em todos os campos, erros ligados por `aria-describedby`, modal nativo `<dialog>` (foco preso e Esc para fechar) e botões com nome do investimento para leitores de tela.

## Bibliotecas

| Biblioteca | Por quê |
|---|---|
| `@angular/*` | Framework: componentes, rotas, formulários reativos e `HttpClient` |
| `rxjs` | Requisições HTTP e o debounce do filtro por dono |
| `vitest` + `jsdom` | Execução dos testes (runner padrão do Angular CLI) |
| `prettier` | Formatação do código |
