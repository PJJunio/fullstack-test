import { CurrencyPipe, DatePipe, PercentPipe } from '@angular/common';
import { AfterViewInit, Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { AbstractControl, FormControl, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { apiErrorMessage } from '../api-error';
import { Investment } from '../investment.models';
import { InvestmentsApi } from '../investments-api';
import { notInFuture, todayIso } from '../local-date';

/**
 * Modal de saque (o Figma sugere modal em vez de página). Saca o valor total e, em seguida,
 * mostra o valor bruto, o imposto e o valor líquido.
 */
@Component({
  selector: 'app-withdraw-dialog',
  imports: [CurrencyPipe, DatePipe, PercentPipe, ReactiveFormsModule],
  templateUrl: './withdraw-dialog.html',
  styleUrl: './withdraw-dialog.scss',
})
export class WithdrawDialog implements AfterViewInit {
  private readonly api = inject(InvestmentsApi);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  readonly investment = input.required<Investment>();
  /** Emitido quando o saque é concluído, com o investimento já sacado. */
  readonly withdrawn = output<Investment>();
  /** Emitido quando o modal é fechado (pelo botão ou pela tecla Esc). */
  readonly closed = output<void>();

  protected readonly today = todayIso();

  protected readonly withdrawalDate = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, notInFuture(), (control) => this.notBeforeCreation(control)],
  });

  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly result = signal<Investment | null>(null);

  ngAfterViewInit(): void {
    const dialog = this.dialog().nativeElement;
    // showModal prende o foco no modal e bloqueia o resto da página.
    if (typeof dialog.showModal === 'function') {
      dialog.showModal();
    } else {
      dialog.setAttribute('open', '');
    }
  }

  protected save(event: Event): void {
    // O form usa um FormControl solto (sem [formGroup]), então o submit nativo precisa ser cancelado aqui.
    event.preventDefault();
    this.submitted.set(true);
    if (this.withdrawalDate.invalid || this.saving()) {
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);

    this.api.withdraw(this.investment().id, this.withdrawalDate.value).subscribe({
      next: (investment) => {
        this.result.set(investment);
        this.saving.set(false);
        this.withdrawn.emit(investment);
      },
      error: (error: unknown) => {
        this.errorMessage.set(apiErrorMessage(error));
        this.saving.set(false);
      },
    });
  }

  protected close(): void {
    const dialog = this.dialog().nativeElement;
    if (dialog.open && typeof dialog.close === 'function') {
      dialog.close();
    }
    this.closed.emit();
  }

  /** Esc dispara "cancel": fecha pelo mesmo caminho do botão, para avisar quem abriu o modal. */
  protected onCancel(event: Event): void {
    event.preventDefault();
    this.close();
  }

  private notBeforeCreation(control: AbstractControl<string>): ValidationErrors | null {
    return control.value && control.value < this.investment().creationDate ? { beforeCreation: true } : null;
  }
}
