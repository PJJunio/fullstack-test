import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../api-error';
import { InvestmentsApi } from '../investments-api';
import { notInFuture, todayIso } from '../local-date';

/** Rejeita texto vazio ou só com espaços (o Validators.required aceita "   "). */
function notBlank(control: AbstractControl<string>): ValidationErrors | null {
  return control.value.trim() ? null : { blank: true };
}

/**
 * Aceita no máximo 2 casas decimais (centavos), como a API.
 * Compara com tolerância porque, em ponto flutuante, 0.29 * 100 resulta em 28.999999999999996.
 */
function maxTwoDecimals(control: AbstractControl<number | null>): ValidationErrors | null {
  const cents = (control.value ?? 0) * 100;
  return Math.abs(cents - Math.round(cents)) < 1e-6 ? null : { decimals: true };
}

@Component({
  selector: 'app-investment-create',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './investment-create.html',
  styleUrl: './investment-create.scss',
})
export class InvestmentCreate {
  private readonly api = inject(InvestmentsApi);
  private readonly router = inject(Router);

  protected readonly today = todayIso();

  protected readonly form = new FormGroup({
    owner: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(200)] }),
    creationDate: new FormControl('', { nonNullable: true, validators: [Validators.required, notInFuture()] }),
    amount: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), maxTwoDecimals]),
  });

  /** Os erros só aparecem depois da primeira tentativa de salvar, para não acusar campos ainda não preenchidos. */
  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected showError(field: keyof typeof this.form.controls): boolean {
    return this.submitted() && this.form.controls[field].invalid;
  }

  protected save(): void {
    this.submitted.set(true);
    if (this.form.invalid || this.saving()) {
      return;
    }

    const { owner, creationDate, amount } = this.form.getRawValue();
    this.saving.set(true);
    this.errorMessage.set(null);

    this.api.create({ owner: owner.trim(), creationDate, amount: amount! }).subscribe({
      next: () => void this.router.navigateByUrl('/'),
      error: (error: unknown) => {
        this.errorMessage.set(apiErrorMessage(error));
        this.saving.set(false);
      },
    });
  }
}
