import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { API_BASE_URL } from '../../api-base-url';
import { InvestmentCreate } from './investment-create';

const BASE_URL = 'http://api.test';

/** Data local no formato yyyy-MM-dd, deslocada em dias a partir de hoje. */
function localDate(offsetDays = 0): string {
  const date = new Date();
  date.setDate(date.getDate() + offsetDays);
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

describe('InvestmentCreate', () => {
  let fixture: ComponentFixture<InvestmentCreate>;
  let http: HttpTestingController;
  let router: Router;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [InvestmentCreate],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: BASE_URL },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(InvestmentCreate);
    element = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function fill(id: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    TestBed.tick();
  }

  function errorFor(id: string): string {
    const describedBy = element.querySelector(`#${id}`)?.getAttribute('aria-describedby');
    return describedBy ? (element.querySelector(`#${describedBy}`)?.textContent?.trim() ?? '') : '';
  }

  function saveButton(): HTMLButtonElement {
    return element.querySelector<HTMLButtonElement>('button[type="submit"]')!;
  }

  it('mostra os campos dono, data e valor com seus rótulos', () => {
    expect(element.querySelector('label[for="owner"]')?.textContent?.trim()).toBe('Dono');
    expect(element.querySelector('label[for="creationDate"]')?.textContent?.trim()).toBe('Data');
    expect(element.querySelector('label[for="amount"]')?.textContent?.trim()).toBe('Valor');
    expect(element.querySelector<HTMLInputElement>('#creationDate')?.max).toBe(localDate());
    expect(saveButton().textContent?.trim()).toBe('Salvar');
  });

  it('não envia o formulário vazio e explica o que falta', async () => {
    await submit();

    expect(errorFor('owner')).toBe('Informe o dono.');
    expect(errorFor('creationDate')).toBe('Informe a data.');
    expect(errorFor('amount')).toBe('Informe um valor maior que zero.');
    http.expectNone(`${BASE_URL}/investments`);
  });

  it('não aceita dono só com espaços', async () => {
    fill('owner', '   ');
    await submit();

    expect(errorFor('owner')).toBe('Informe o dono.');
  });

  it('não aceita data no futuro', async () => {
    fill('creationDate', localDate(1));
    await submit();

    expect(errorFor('creationDate')).toBe('A data não pode estar no futuro.');
  });

  it('não aceita valor zero ou negativo', async () => {
    fill('amount', '0');
    await submit();

    expect(errorFor('amount')).toBe('Informe um valor maior que zero.');
  });

  it('não aceita valor com mais de 2 casas decimais', async () => {
    fill('owner', 'Ana Souza');
    fill('creationDate', '2025-06-15');
    fill('amount', '100.999');
    await submit();

    expect(errorFor('amount')).toBe('Informe um valor com no máximo 2 casas decimais.');
    http.expectNone(`${BASE_URL}/investments`);
  });

  it('cria o investimento e volta para a lista', async () => {
    fill('owner', '  Ana Souza  ');
    fill('creationDate', '2025-06-15');
    fill('amount', '1000.50');
    await submit();

    const request = http.expectOne(`${BASE_URL}/investments`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ owner: 'Ana Souza', creationDate: '2025-06-15', amount: 1000.5 });
    request.flush({});
    await fixture.whenStable();

    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
  });

  it('desabilita o botão enquanto salva', async () => {
    fill('owner', 'Ana');
    fill('creationDate', localDate());
    fill('amount', '100');
    await submit();
    await fixture.whenStable();

    expect(saveButton().disabled).toBe(true);
    expect(saveButton().textContent?.trim()).toBe('Salvando…');

    http.expectOne(`${BASE_URL}/investments`).flush({});
  });

  it('mostra o erro devolvido pela API e permite tentar de novo', async () => {
    fill('owner', 'Ana');
    fill('creationDate', localDate());
    fill('amount', '100');
    await submit();

    http
      .expectOne(`${BASE_URL}/investments`)
      .flush(
        { title: 'Dados inválidos', status: 400, detail: 'A data de criação não pode estar no futuro.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'A data de criação não pode estar no futuro.',
    );
    expect(saveButton().disabled).toBe(false);
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('tem um link para cancelar e voltar para a lista', () => {
    expect(element.querySelector('a[href="/"]')?.textContent?.trim()).toBe('Cancelar');
  });
});
