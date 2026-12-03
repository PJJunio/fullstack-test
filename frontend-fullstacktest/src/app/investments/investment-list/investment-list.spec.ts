import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { LOCALE_ID, DEFAULT_CURRENCY_CODE } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { provideRouter } from '@angular/router';
import { API_BASE_URL } from '../../api-base-url';
import { Investment, InvestmentList as InvestmentListPage } from '../investment.models';
import { InvestmentList } from './investment-list';

const BASE_URL = 'http://api.test';

function investment(overrides: Partial<Investment> = {}): Investment {
  return {
    id: crypto.randomUUID(),
    owner: 'Ana Souza',
    creationDate: '2022-11-15',
    initialAmount: 2300,
    gains: 0.5,
    expectedBalance: 2300.5,
    status: 'active',
    withdrawal: null,
    ...overrides,
  };
}

function page(overrides: Partial<InvestmentListPage> = {}): InvestmentListPage {
  return { items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0, totalBalance: 0, ...overrides };
}

describe('InvestmentList', () => {
  let fixture: ComponentFixture<InvestmentList>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeAll(() => registerLocaleData(localePt));

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InvestmentList],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: BASE_URL },
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: DEFAULT_CURRENCY_CODE, useValue: 'BRL' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InvestmentList);
    element = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => http.verify());

  /**
   * Responde à requisição pendente da lista e renderiza o resultado.
   * Antes da resposta usa TestBed.tick(): o rxResource mantém a aplicação "ocupada" enquanto carrega,
   * então whenStable() só pode ser aguardado depois do flush.
   */
  async function respond(response: InvestmentListPage): Promise<TestRequest> {
    TestBed.tick();
    const request = http.expectOne((r) => r.url === `${BASE_URL}/investments`);
    request.flush(response);
    await fixture.whenStable();
    return request;
  }

  function text(selector: string): string {
    return element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  }

  function rows(): string[][] {
    return Array.from(element.querySelectorAll('tbody tr')).map((row) =>
      Array.from(row.querySelectorAll('td')).map((cell) => cell.textContent?.replace(/\s+/g, ' ').trim() ?? ''),
    );
  }

  function type(selector: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    TestBed.tick();
  }

  it('carrega a primeira página com 10 itens', async () => {
    const request = await respond(page());

    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.get('pageSize')).toBe('10');
  });

  it('mostra o saldo total dos investimentos ativos no card Balance', async () => {
    await respond(page({ totalBalance: 8250 }));

    expect(text('[data-testid="total-balance"]')).toBe('R$ 8.250,00');
  });

  it('lista data, dono, valor, saldo atual e status de cada investimento', async () => {
    await respond(
      page({
        items: [
          investment({ creationDate: '2022-11-15', owner: 'Ana Souza', initialAmount: 2300, expectedBalance: 2300.5 }),
          investment({
            creationDate: '2021-03-15',
            owner: 'Bruno Lima',
            initialAmount: 234,
            expectedBalance: 250.1,
            status: 'withdrawn',
          }),
        ],
        totalCount: 2,
        totalPages: 1,
      }),
    );

    // Investimento sacado: o dinheiro já saiu, então o saldo atual é zero e não há botão de saque.
    expect(rows()).toEqual([
      ['15/11/2022', 'Ana Souza', 'R$ 2.300,00', 'R$ 2.300,50', 'Investido', 'Ver Sacar'],
      ['15/03/2021', 'Bruno Lima', 'R$ 234,00', 'R$ 0,00', 'Sacado', 'Ver'],
    ]);
  });

  it('tem um link "Ver" para o detalhe de cada investimento', async () => {
    await respond(page({ items: [investment({ id: 'abc-123', owner: 'Ana Souza' })], totalCount: 1, totalPages: 1 }));

    const link = element.querySelector('a[href="/investimentos/abc-123"]');
    expect(link?.textContent?.trim()).toBe('Ver');
    expect(link?.getAttribute('aria-label')).toBe('Ver investimento de Ana Souza');
  });

  it('avisa quando não há investimentos', async () => {
    await respond(page());

    expect(text('[data-testid="empty"]')).toBe('Nenhum investimento encontrado.');
    expect(element.querySelector('table')).toBeNull();
  });

  it('mostra a mensagem de erro da API', async () => {
    TestBed.tick();
    http
      .expectOne((r) => r.url === `${BASE_URL}/investments`)
      .flush(
        { title: 'Dados inválidos', status: 400, detail: 'A data inicial não pode ser posterior à data final.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    expect(text('[role="alert"]')).toBe('A data inicial não pode ser posterior à data final.');
  });

  it('filtra pelo período da data de criação e volta para a primeira página', async () => {
    await respond(page({ items: [investment()], page: 1, totalCount: 30, totalPages: 3 }));
    element.querySelector<HTMLButtonElement>('[data-testid="next-page"]')!.click();
    await respond(page({ items: [investment()], page: 2, totalCount: 30, totalPages: 3 }));

    type('#filter-from', '2022-01-01');
    let request = await respond(page());
    expect(request.request.params.get('from')).toBe('2022-01-01');
    expect(request.request.params.get('page')).toBe('1');

    type('#filter-to', '2022-12-31');
    request = await respond(page());
    expect(request.request.params.get('from')).toBe('2022-01-01');
    expect(request.request.params.get('to')).toBe('2022-12-31');
  });

  it('filtra pelo dono depois que a digitação para', async () => {
    await respond(page());

    type('#filter-owner', 'An');
    type('#filter-owner', 'Ana');
    http.expectNone((r) => r.url === `${BASE_URL}/investments`);

    // Espera real um pouco além dos 300 ms de debounce (relógio falso trava o whenStable).
    await new Promise((resolve) => setTimeout(resolve, 350));
    const request = await respond(page());
    expect(request.request.params.get('owner')).toBe('Ana');
  });

  it('navega entre as páginas', async () => {
    await respond(page({ items: [investment()], page: 1, totalCount: 25, totalPages: 3 }));
    const previous = () => element.querySelector<HTMLButtonElement>('[data-testid="previous-page"]')!;
    const next = () => element.querySelector<HTMLButtonElement>('[data-testid="next-page"]')!;

    expect(text('[data-testid="page-info"]')).toBe('Página 1 de 3');
    expect(previous().disabled).toBe(true);
    expect(next().disabled).toBe(false);

    next().click();
    const request = await respond(page({ items: [investment()], page: 2, totalCount: 25, totalPages: 3 }));
    expect(request.request.params.get('page')).toBe('2');
    expect(text('[data-testid="page-info"]')).toBe('Página 2 de 3');
    expect(previous().disabled).toBe(false);
  });

  it('desabilita "Próxima" na última página', async () => {
    await respond(page({ items: [investment()], page: 1, totalCount: 1, totalPages: 1 }));

    expect(element.querySelector<HTMLButtonElement>('[data-testid="next-page"]')!.disabled).toBe(true);
  });

  it('tem um botão para criar um novo investimento', async () => {
    await respond(page());

    expect(element.querySelector('a[href="/investimentos/novo"]')?.textContent?.trim()).toBe('Novo');
  });

  describe('saque', () => {
    const active = investment({ id: 'active-id', owner: 'Ana Souza' });
    const withdrawnInvestment = investment({ id: 'withdrawn-id', status: 'withdrawn' });

    function withdrawButtons(): HTMLButtonElement[] {
      return Array.from(element.querySelectorAll<HTMLButtonElement>('[data-testid="withdraw"]'));
    }

    it('oferece "Sacar" apenas para investimentos ativos', async () => {
      await respond(page({ items: [active, withdrawnInvestment], totalCount: 2, totalPages: 1 }));

      const buttons = withdrawButtons();
      expect(buttons).toHaveLength(1);
      expect(buttons[0].closest('tr')?.textContent).toContain('Investido');
      expect(buttons[0].getAttribute('aria-label')).toBe('Sacar investimento de Ana Souza');
    });

    it('abre o modal de saque do investimento escolhido', async () => {
      await respond(page({ items: [active], totalCount: 1, totalPages: 1 }));
      expect(element.querySelector('app-withdraw-dialog')).toBeNull();

      withdrawButtons()[0].click();
      await fixture.whenStable();

      expect(element.querySelector<HTMLInputElement>('app-withdraw-dialog #withdraw-id')?.value).toBe('active-id');
    });

    it('recarrega a lista ao fechar o modal depois de um saque', async () => {
      await respond(page({ items: [active], totalCount: 1, totalPages: 1, totalBalance: 2300.5 }));
      withdrawButtons()[0].click();
      await fixture.whenStable();

      const dialog = element.querySelector('app-withdraw-dialog')!;
      const dateInput = dialog.querySelector<HTMLInputElement>('#withdrawalDate')!;
      dateInput.value = '2023-01-15';
      dateInput.dispatchEvent(new Event('input'));
      dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      TestBed.tick();
      http
        .expectOne(`${BASE_URL}/investments/active-id/withdrawal`)
        .flush({ ...active, status: 'withdrawn', withdrawal: { withdrawalDate: '2023-01-15', grossAmount: 2300.5, taxRate: 0.225, tax: 0.11, netAmount: 2300.39 } });
      await fixture.whenStable();

      dialog.querySelector<HTMLButtonElement>('[data-testid="close"]')!.click();
      await respond(page({ items: [{ ...active, status: 'withdrawn' }], totalCount: 1, totalPages: 1, totalBalance: 0 }));

      expect(element.querySelector('app-withdraw-dialog')).toBeNull();
      expect(text('[data-testid="total-balance"]')).toBe('R$ 0,00');
    });

    it('não recarrega a lista ao fechar o modal sem sacar', async () => {
      await respond(page({ items: [active], totalCount: 1, totalPages: 1 }));
      withdrawButtons()[0].click();
      await fixture.whenStable();

      element.querySelector<HTMLButtonElement>('app-withdraw-dialog [data-testid="close"]')!.click();
      await fixture.whenStable();

      expect(element.querySelector('app-withdraw-dialog')).toBeNull();
      http.expectNone((r) => r.url === `${BASE_URL}/investments`);
    });
  });
});
