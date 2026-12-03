// Formatos trocados com a API (espelham os contratos do backend). Datas no formato yyyy-MM-dd.

export type InvestmentStatus = 'active' | 'withdrawn';

export interface Withdrawal {
  withdrawalDate: string;
  /** Valor investido + ganhos até a data do saque. */
  grossAmount: number;
  /** Alíquota aplicada sobre o ganho (0.225, 0.185 ou 0.15). */
  taxRate: number;
  tax: number;
  /** Valor recebido: bruto - imposto. */
  netAmount: number;
}

export interface Investment {
  id: string;
  owner: string;
  creationDate: string;
  initialAmount: number;
  gains: number;
  /** Valor investido + ganhos, até hoje ou até a data do saque. */
  expectedBalance: number;
  status: InvestmentStatus;
  withdrawal: Withdrawal | null;
}

export interface InvestmentList {
  items: Investment[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  /** Soma do saldo dos investimentos ativos que atendem aos filtros (todas as páginas). */
  totalBalance: number;
}

export interface InvestmentListFilters {
  owner?: string;
  from?: string;
  to?: string;
  page?: number;
  pageSize?: number;
}

export interface CreateInvestmentRequest {
  owner: string;
  creationDate: string;
  amount: number;
}
