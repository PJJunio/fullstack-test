import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localePt from '@angular/common/locales/pt';
import { DEFAULT_CURRENCY_CODE, LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { API_BASE_URL } from '../../api-base-url';
import { Investment } from '../investment.models';
import { InvestmentDetail } from './investment-detail';

const BASE_URL = 'http://api.test';
const ID = '6f1c1b0e-0000-0000-0000-000000000001';

const active: Investment = {
  id: ID,
  owner: 'Ana Souza',
  creationDate: '2025-06-15',
  initialAmount: 1000,
  gains: 64.22,
  expectedBalance: 1064.22,
  status: 'active',
  withdrawal: null,
};

const withdrawn: Investment = {
  ...active,
  gains: 58.71,
  expectedBalance: 1058.71,
  status: 'withdrawn',
  withdrawal: { withdrawalDate: '2026-06-14', grossAmount: 1058.71, taxRate: 0.225, tax: 13.21, netAmount: 1045.5 },
};

describe('InvestmentDetail', () => {
  let fixture: ComponentFixture<InvestmentDetail>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeAll(() => registerLocaleData(localePt));

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InvestmentDetail],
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
    fixture = TestBed.createComponent(InvestmentDetail);
    fixture.componentRef.setInput('id', ID);
    element = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => http.verify());

  /** Responde à busca do investimento (TestBed.tick antes: o rxResource mantém a aplicação ocupada até a resposta). */
  async function respond(investment: Investment): Promise<void> {
    TestBed.tick();
    http.expectOne(`${BASE_URL}/investments/${ID}`).flush(investment);
    await fixture.whenStable();
  }

  const text = (selector: string) => element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

  /** Valor exibido para cada rótulo da lista de detalhes (dt -> dd). */
  function details(selector: string): Record<string, string> {
    const entries = Array.from(element.querySelectorAll(`${selector} dt`)).map((term) => [
      term.textContent?.replace(/\s+/g, ' ').trim() ?? '',
      term.nextElementSibling?.textContent?.replace(/\s+/g, ' ').trim() ?? '',
    ]);
    return Object.fromEntries(entries);
  }

  it('mostra os dados, os ganhos e o saldo de um investimento ativo', async () => {
    await respond(active);

    expect(text('h1')).toBe('Investimento de Ana Souza');
    expect(text('.pill')).toBe('Investido');
    expect(details('[data-testid="summary"]')).toEqual({
      ID: ID,
      Dono: 'Ana Souza',
      'Data de criação': '15/06/2025',
      'Valor investido': 'R$ 1.000,00',
      Ganhos: 'R$ 64,22',
      'Saldo atual': 'R$ 1.064,22',
    });
    expect(element.querySelector('[data-testid="withdrawal"]')).toBeNull();
  });

  it('mostra o saque com imposto e valor líquido de um investimento sacado', async () => {
    await respond(withdrawn);

    expect(text('.pill')).toBe('Sacado');
    expect(details('[data-testid="summary"]')['Saldo na data do saque']).toBe('R$ 1.058,71');
    expect(details('[data-testid="withdrawal"]')).toEqual({
      'Data do saque': '14/06/2026',
      'Valor bruto': 'R$ 1.058,71',
      'Imposto (22,5% sobre o ganho)': 'R$ 13,21',
      'Valor líquido': 'R$ 1.045,50',
    });
    expect(element.querySelector('[data-testid="withdraw"]')).toBeNull();
  });

  it('permite sacar um investimento ativo e atualiza a página depois', async () => {
    await respond(active);

    element.querySelector<HTMLButtonElement>('[data-testid="withdraw"]')!.click();
    await fixture.whenStable();
    const dialog = element.querySelector('app-withdraw-dialog')!;
    const dateInput = dialog.querySelector<HTMLInputElement>('#withdrawalDate')!;
    dateInput.value = '2026-06-14';
    dateInput.dispatchEvent(new Event('input'));
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.tick();
    http.expectOne(`${BASE_URL}/investments/${ID}/withdrawal`).flush(withdrawn);
    await fixture.whenStable();

    dialog.querySelector<HTMLButtonElement>('[data-testid="close"]')!.click();
    await respond(withdrawn);

    expect(element.querySelector('app-withdraw-dialog')).toBeNull();
    expect(text('.pill')).toBe('Sacado');
  });

  it('mostra a mensagem da API quando o investimento não existe', async () => {
    TestBed.tick();
    http
      .expectOne(`${BASE_URL}/investments/${ID}`)
      .flush(
        { title: 'Investimento não encontrado', status: 404, detail: `Investimento ${ID} não encontrado.` },
        { status: 404, statusText: 'Not Found' },
      );
    await fixture.whenStable();

    expect(text('[role="alert"]')).toBe(`Investimento ${ID} não encontrado.`);
  });

  it('tem um link para voltar à lista', async () => {
    await respond(active);

    expect(element.querySelector('a[href="/"]')?.textContent?.trim()).toBe('Voltar para a lista');
  });
});
