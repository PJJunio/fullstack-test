import { InjectionToken } from '@angular/core';

/**
 * Endereço base da API. Injetado (em vez de lido direto do environment) para os testes poderem trocá-lo.
 */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL');
