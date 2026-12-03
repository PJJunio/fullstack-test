import { FormControl } from '@angular/forms';
import { notInFuture, todayIso } from './local-date';

describe('todayIso', () => {
  it('usa a data local, não a data em UTC', () => {
    // 23h30 do dia 15 no horário local: em UTC (Brasil, UTC-3) já seria dia 16.
    expect(todayIso(new Date(2026, 5, 15, 23, 30))).toBe('2026-06-15');
  });

  it('completa mês e dia com zero à esquerda', () => {
    expect(todayIso(new Date(2026, 0, 5))).toBe('2026-01-05');
  });
});

describe('notInFuture', () => {
  const validate = (value: string) => notInFuture()(new FormControl(value));

  it('aceita hoje, datas passadas e campo vazio', () => {
    expect(validate(todayIso())).toBeNull();
    expect(validate('2020-01-01')).toBeNull();
    expect(validate('')).toBeNull();
  });

  it('rejeita datas futuras', () => {
    expect(validate('2999-01-01')).toEqual({ future: true });
  });
});
