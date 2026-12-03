import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api-base-url';
import { Investment, InvestmentList } from './investment.models';
import { InvestmentsApi } from './investments-api';

const BASE_URL = 'http://api.test';

const investment: Investment = {
  id: '6f1c1b0e-0000-0000-0000-000000000001',
  owner: 'Ana',
  creationDate: '2025-06-15',
  initialAmount: 1000,
  gains: 64.22,
  expectedBalance: 1064.22,
  status: 'active',
  withdrawal: null,
};

describe('InvestmentsApi', () => {
  let api: InvestmentsApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: BASE_URL }],
    });
    api = TestBed.inject(InvestmentsApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  describe('list', () => {
    it('envia filtros e paginação como query string', async () => {
      const page: InvestmentList = {
        items: [investment],
        page: 2,
        pageSize: 5,
        totalCount: 6,
        totalPages: 2,
        totalBalance: 1064.22,
      };

      const result = firstValueFrom(
        api.list({ owner: 'Ana', from: '2025-01-01', to: '2025-12-31', page: 2, pageSize: 5 }),
      );

      const request = http.expectOne((r) => r.url === `${BASE_URL}/investments`);
      expect(request.request.method).toBe('GET');
      expect(request.request.params.get('owner')).toBe('Ana');
      expect(request.request.params.get('from')).toBe('2025-01-01');
      expect(request.request.params.get('to')).toBe('2025-12-31');
      expect(request.request.params.get('page')).toBe('2');
      expect(request.request.params.get('pageSize')).toBe('5');
      request.flush(page);

      expect(await result).toEqual(page);
    });

    it('omite filtros vazios e remove espaços do dono', () => {
      api.list({ owner: '  Ana  ', from: '', to: undefined }).subscribe();

      const request = http.expectOne((r) => r.url === `${BASE_URL}/investments`);
      expect(request.request.params.keys()).toEqual(['owner']);
      expect(request.request.params.get('owner')).toBe('Ana');
      request.flush({});
    });

    it('não envia o dono quando ele só tem espaços', () => {
      api.list({ owner: '   ' }).subscribe();

      const request = http.expectOne((r) => r.url === `${BASE_URL}/investments`);
      expect(request.request.params.keys()).toEqual([]);
      request.flush({});
    });
  });

  it('get busca um investimento pelo id', async () => {
    const result = firstValueFrom(api.get(investment.id));

    const request = http.expectOne(`${BASE_URL}/investments/${investment.id}`);
    expect(request.request.method).toBe('GET');
    request.flush(investment);

    expect(await result).toEqual(investment);
  });

  it('create envia os dados do novo investimento', async () => {
    const result = firstValueFrom(api.create({ owner: 'Ana', creationDate: '2025-06-15', amount: 1000 }));

    const request = http.expectOne(`${BASE_URL}/investments`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ owner: 'Ana', creationDate: '2025-06-15', amount: 1000 });
    request.flush(investment);

    expect(await result).toEqual(investment);
  });

  it('withdraw envia a data do saque', async () => {
    const withdrawn: Investment = {
      ...investment,
      status: 'withdrawn',
      withdrawal: { withdrawalDate: '2026-06-14', grossAmount: 1058.71, taxRate: 0.225, tax: 13.21, netAmount: 1045.5 },
    };

    const result = firstValueFrom(api.withdraw(investment.id, '2026-06-14'));

    const request = http.expectOne(`${BASE_URL}/investments/${investment.id}/withdrawal`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ withdrawalDate: '2026-06-14' });
    request.flush(withdrawn);

    expect(await result).toEqual(withdrawn);
  });
});
