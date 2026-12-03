import { HttpErrorResponse } from '@angular/common/http';
import { apiErrorMessage } from './api-error';

describe('apiErrorMessage', () => {
  it('usa o detail do ProblemDetails devolvido pela API', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { title: 'Dados inválidos', status: 400, detail: 'O valor do investimento deve ser maior que zero.' },
    });

    expect(apiErrorMessage(error)).toBe('O valor do investimento deve ser maior que zero.');
  });

  it('usa o title quando não há detail', () => {
    const error = new HttpErrorResponse({ status: 404, error: { title: 'Investimento não encontrado', status: 404 } });

    expect(apiErrorMessage(error)).toBe('Investimento não encontrado');
  });

  it('avisa quando a API está fora do ar', () => {
    const error = new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') });

    expect(apiErrorMessage(error)).toBe('Não foi possível conectar à API. Verifique se ela está em execução.');
  });

  it('usa uma mensagem genérica para respostas sem ProblemDetails', () => {
    const error = new HttpErrorResponse({ status: 500, error: 'Internal Server Error' });

    expect(apiErrorMessage(error)).toBe('Ocorreu um erro inesperado. Tente novamente.');
  });

  it('usa uma mensagem genérica para erros que não vieram do HTTP', () => {
    expect(apiErrorMessage(new Error('boom'))).toBe('Ocorreu um erro inesperado. Tente novamente.');
  });
});
