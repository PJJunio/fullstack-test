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
    amount: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01)]),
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
