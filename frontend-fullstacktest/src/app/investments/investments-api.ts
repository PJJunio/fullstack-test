import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../api-base-url';
import { CreateInvestmentRequest, Investment, InvestmentList, InvestmentListFilters } from './investment.models';

/**
 * Cliente HTTP da API de investimentos.
 */
@Injectable({ providedIn: 'root' })
export class InvestmentsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(API_BASE_URL)}/investments`;

  list(filters: InvestmentListFilters = {}): Observable<InvestmentList> {
    return this.http.get<InvestmentList>(this.baseUrl, { params: toParams(filters) });
  }

  get(id: string): Observable<Investment> {
    return this.http.get<Investment>(`${this.baseUrl}/${id}`);
  }

  create(request: CreateInvestmentRequest): Observable<Investment> {
    return this.http.post<Investment>(this.baseUrl, request);
  }

  withdraw(id: string, withdrawalDate: string): Observable<Investment> {
    return this.http.post<Investment>(`${this.baseUrl}/${id}/withdrawal`, { withdrawalDate });
  }
}

/**
 * Monta a query string só com os filtros preenchidos (a API trata ausência como "sem filtro").
 */
function toParams(filters: InvestmentListFilters): HttpParams {
  let params = new HttpParams();

  for (const [key, value] of Object.entries(filters)) {
    const normalized = typeof value === 'string' ? value.trim() : value;
    if (normalized !== undefined && normalized !== null && normalized !== '') {
      params = params.set(key, String(normalized));
    }
  }

  return params;
}
