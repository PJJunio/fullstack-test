import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Data de hoje no fuso do usuário, no formato yyyy-MM-dd (o mesmo dos inputs type="date" e da API).
 * Não usa toISOString(): ela converte para UTC e, à noite no Brasil, já devolveria o dia seguinte.
 */
export function todayIso(now: Date = new Date()): string {
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

/**
 * Rejeita datas depois de hoje. Datas yyyy-MM-dd podem ser comparadas como texto.
 */
export function notInFuture(): ValidatorFn {
  return (control: AbstractControl<string>): ValidationErrors | null =>
    control.value && control.value > todayIso() ? { future: true } : null;
}
