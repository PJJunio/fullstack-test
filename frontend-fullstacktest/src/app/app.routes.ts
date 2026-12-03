import { Routes } from '@angular/router';
import { InvestmentCreate } from './investments/investment-create/investment-create';
import { InvestmentDetail } from './investments/investment-detail/investment-detail';
import { InvestmentList } from './investments/investment-list/investment-list';

export const routes: Routes = [
  { path: '', component: InvestmentList, title: 'Investimentos' },
  { path: 'investimentos/novo', component: InvestmentCreate, title: 'Novo investimento' },
  { path: 'investimentos/:id', component: InvestmentDetail, title: 'Detalhe do investimento' },
  { path: '**', redirectTo: '' },
];
