import { Routes } from '@angular/router';
import { InvestmentList } from './investments/investment-list/investment-list';

export const routes: Routes = [
  { path: '', component: InvestmentList, title: 'Investimentos' },
  { path: '**', redirectTo: '' },
];
