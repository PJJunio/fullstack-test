import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { rxResource, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { apiErrorMessage } from '../api-error';
import { Investment } from '../investment.models';
import { InvestmentsApi } from '../investments-api';
import { WithdrawDialog } from '../withdraw-dialog/withdraw-dialog';

/** Espera a digitação parar antes de filtrar pelo dono, para não disparar uma requisição por tecla. */
const OWNER_DEBOUNCE_MS = 300;

@Component({
  selector: 'app-investment-list',
  imports: [CurrencyPipe, DatePipe, RouterLink, WithdrawDialog],
  templateUrl: './investment-list.html',
  styleUrl: './investment-list.scss',
})
export class InvestmentList {
  private readonly api = inject(InvestmentsApi);

  protected readonly pageSize = 10;

  protected readonly ownerInput = signal('');
  private readonly owner = toSignal(
    toObservable(this.ownerInput).pipe(debounceTime(OWNER_DEBOUNCE_MS), distinctUntilChanged()),
    { initialValue: '' },
  );
  protected readonly from = signal('');
  protected readonly to = signal('');

  /** Volta para a primeira página sempre que algum filtro muda. */
  protected readonly page = linkedSignal({
    source: () => [this.owner(), this.from(), this.to()],
    computation: () => 1,
  });

  protected readonly investments = rxResource({
    params: () => ({
      owner: this.owner(),
      from: this.from(),
      to: this.to(),
      page: this.page(),
      pageSize: this.pageSize,
    }),
    stream: ({ params }) => this.api.list(params),
  });

  protected readonly errorMessage = computed(() =>
    this.investments.error() ? apiErrorMessage(this.investments.error()) : null,
  );

  /** Investimento com o modal de saque aberto (null: modal fechado). */
  protected readonly selectedForWithdrawal = signal<Investment | null>(null);
  /** Se um saque foi concluído no modal aberto: ao fechar, a lista e o saldo são recarregados. */
  protected withdrawalDone = false;

  protected closeWithdrawal(): void {
    this.selectedForWithdrawal.set(null);
    if (this.withdrawalDone) {
      this.withdrawalDone = false;
      this.investments.reload();
    }
  }

  /** Depois do saque o dinheiro já saiu do investimento: o saldo atual é zero. */
  protected currentBalance(investment: Investment): number {
    return investment.status === 'withdrawn' ? 0 : investment.expectedBalance;
  }

  protected goToPage(page: number): void {
    this.page.set(page);
  }
}
