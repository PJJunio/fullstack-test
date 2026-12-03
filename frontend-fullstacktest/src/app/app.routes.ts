import { Routes } from '@angular/router';
import { InvestmentCreate } from './investments/investment-create/investment-create';
import { InvestmentList } from './investments/investment-list/investment-list';

export const routes: Routes = [
  { path: '', component: InvestmentList, title: 'Investimentos' },
  { path: 'investimentos/novo', component: InvestmentCreate, title: 'Novo investimento' },
  { path: '**', redirectTo: '' },
];
