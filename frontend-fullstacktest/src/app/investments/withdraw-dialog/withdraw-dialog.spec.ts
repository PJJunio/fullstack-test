import { registerLocaleData } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import localePt from '@angular/common/locales/pt';
import { DEFAULT_CURRENCY_CODE, LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../../api-base-url';
import { Investment } from '../investment.models';
import { todayIso } from '../local-date';
import { WithdrawDialog } from './withdraw-dialog';

const BASE_URL = 'http://api.test';

const investment: Investment = {
  id: '6f1c1b0e-0000-0000-0000-000000000001',
  owner: 'Ana Souza',
  creationDate: '2025-06-15',
  initialAmount: 1000,
  gains: 64.22,
  expectedBalance: 1064.22,
  status: 'active',
  withdrawal: null,
};

const withdrawn: Investment = {
  ...investment,
  status: 'withdrawn',
  gains: 58.71,
  expectedBalance: 1058.71,
  withdrawal: { withdrawalDate: '2026-06-14', grossAmount: 1058.71, taxRate: 0.225, tax: 13.21, netAmount: 1045.5 },
};

describe('WithdrawDialog', () => {
  let fixture: ComponentFixture<WithdrawDialog>;
  let http: HttpTestingController;
  let element: HTMLElement;
  let withdrawnEvents: Investment[];
  let closedEvents: number;

  beforeAll(() => registerLocaleData(localePt));

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [WithdrawDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: BASE_URL },
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: DEFAULT_CURRENCY_CODE, useValue: 'BRL' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(WithdrawDialog);
    fixture.componentRef.setInput('investment', investment);
    withdrawnEvents = [];
    closedEvents = 0;
    fixture.componentInstance.withdrawn.subscribe((value) => withdrawnEvents.push(value));
    fixture.componentInstance.closed.subscribe(() => closedEvents++);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  const input = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!;
  const text = (selector: string) => element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim() ?? '';

  function fillDate(value: string): void {
    input('withdrawalDate').value = value;
    input('withdrawalDate').dispatchEvent(new Event('input'));
  }

  function submit(): void {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.tick();
  }

  function dateError(): string {
    const id = input('withdrawalDate').getAttribute('aria-describedby');
    return id ? text(`#${id}`) : '';
  }

  it('abre como modal com o título do saque', () => {
    const dialog = element.querySelector('dialog')!;

    expect(dialog.open).toBe(true);
    expect(text('dialog h2')).toBe('Sacar investimento');
  });

  it('mostra id, dono e valor investido sem permitir edição', () => {
    expect(input('withdraw-id').value).toBe(investment.id);
    expect(input('withdraw-owner').value).toBe('Ana Souza');
    expect(input('withdraw-amount').value).toBe('R$ 1.000,00');
    for (const id of ['withdraw-id', 'withdraw-owner', 'withdraw-amount']) {
      expect(input(id).readOnly).toBe(true);
    }
  });

  it('limita a data do saque entre a criação e hoje', () => {
    expect(input('withdrawalDate').min).toBe('2025-06-15');
    expect(input('withdrawalDate').max).toBe(todayIso());
  });

  it('exige a data do saque', () => {
    submit();

    expect(dateError()).toBe('Informe a data do saque.');
    http.expectNone(`${BASE_URL}/investments/${investment.id}/withdrawal`);
  });

  it('não aceita data anterior à criação', () => {
    fillDate('2025-06-14');
    submit();

    expect(dateError()).toBe('A data do saque não pode ser anterior à criação (15/06/2025).');
  });

  it('não aceita data no futuro', () => {
    fillDate('2999-01-01');
    submit();

    expect(dateError()).toBe('A data do saque não pode estar no futuro.');
  });

  it('saca e mostra o valor bruto, o imposto e o valor líquido', async () => {
    fillDate('2026-06-14');
    submit();

    const request = http.expectOne(`${BASE_URL}/investments/${investment.id}/withdrawal`);
    expect(request.request.body).toEqual({ withdrawalDate: '2026-06-14' });
    request.flush(withdrawn);
    await fixture.whenStable();

    expect(text('[data-testid="gross-amount"]')).toBe('R$ 1.058,71');
    expect(text('[data-testid="tax"]')).toBe('R$ 13,21');
    expect(text('[data-testid="tax-rate"]')).toBe('22,5% sobre o ganho de R$ 58,71');
    expect(text('[data-testid="net-amount"]')).toBe('R$ 1.045,50');
    expect(element.querySelector('form')).toBeNull();
    expect(withdrawnEvents).toEqual([withdrawn]);
  });

  it('mostra o erro devolvido pela API', async () => {
    fillDate('2026-06-14');
    submit();

    http
      .expectOne(`${BASE_URL}/investments/${investment.id}/withdrawal`)
      .flush(
        { title: 'Investimento já sacado', status: 409, detail: 'O investimento já foi sacado.' },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();

    expect(text('[role="alert"]')).toBe('O investimento já foi sacado.');
    expect(element.querySelector<HTMLButtonElement>('button[type="submit"]')!.disabled).toBe(false);
    expect(withdrawnEvents).toEqual([]);
  });

  it('avisa quem abriu o modal quando ele é fechado', () => {
    element.querySelector<HTMLButtonElement>('[data-testid="close"]')!.click();

    expect(closedEvents).toBe(1);
  });
});
