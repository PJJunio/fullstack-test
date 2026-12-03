import { CurrencyPipe, DatePipe, PercentPipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { apiErrorMessage } from '../api-error';
import { InvestmentsApi } from '../investments-api';
import { WithdrawDialog } from '../withdraw-dialog/withdraw-dialog';

/**
 * Detalhe de um investimento: valor inicial, ganhos e saldo; se sacado, o saque com imposto e valor líquido.
 */
@Component({
  selector: 'app-investment-detail',
  imports: [CurrencyPipe, DatePipe, PercentPipe, RouterLink, WithdrawDialog],
  templateUrl: './investment-detail.html',
  styleUrl: './investment-detail.scss',
})
export class InvestmentDetail {
  private readonly api = inject(InvestmentsApi);

  /** Id vindo da rota /investimentos/:id (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly investment = rxResource({
    params: () => this.id(),
    stream: ({ params: id }) => this.api.get(id),
  });

  protected readonly errorMessage = computed(() =>
    this.investment.error() ? apiErrorMessage(this.investment.error()) : null,
  );

  protected readonly withdrawalOpen = signal(false);
  /** Se um saque foi concluído no modal aberto: ao fechar, os dados são recarregados. */
  protected withdrawalDone = false;

  protected closeWithdrawal(): void {
    this.withdrawalOpen.set(false);
    if (this.withdrawalDone) {
      this.withdrawalDone = false;
      this.investment.reload();
    }
  }
}
