import { HttpErrorResponse } from '@angular/common/http';

const CONNECTION_ERROR = 'Não foi possível conectar à API. Verifique se ela está em execução.';
const UNEXPECTED_ERROR = 'Ocorreu um erro inesperado. Tente novamente.';

/**
 * Mensagem para exibir ao usuário a partir de um erro da API.
 * A API responde erros como ProblemDetails, com title e detail já em português.
 */
export function apiErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return UNEXPECTED_ERROR;
  }

  // Status 0: a requisição nem chegou à API (fora do ar, CORS ou sem rede).
  if (error.status === 0) {
    return CONNECTION_ERROR;
  }

  const problem = error.error as { title?: unknown; detail?: unknown } | null;
  if (problem && typeof problem === 'object') {
    if (typeof problem.detail === 'string' && problem.detail) {
      return problem.detail;
    }
    if (typeof problem.title === 'string' && problem.title) {
      return problem.title;
    }
  }

  return UNEXPECTED_ERROR;
}
