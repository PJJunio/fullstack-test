import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { DEFAULT_CURRENCY_CODE, LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from './api-base-url';
import { appConfig } from './app.config';

describe('appConfig', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [...appConfig.providers, CurrencyPipe, DatePipe] });
  });

  it('usa o idioma pt-BR e o real como moeda padrão', () => {
    expect(TestBed.inject(LOCALE_ID)).toBe('pt-BR');
    expect(TestBed.inject(DEFAULT_CURRENCY_CODE)).toBe('BRL');
  });

  it('formata valores e datas no padrão brasileiro', () => {
    const currency = TestBed.inject(CurrencyPipe);
    const date = TestBed.inject(DatePipe);

    // O Angular separa o símbolo do valor com espaço não separável ( ).
    expect(currency.transform(8250)).toBe('R$ 8.250,00');
    expect(date.transform('2022-11-15', 'dd/MM/yyyy')).toBe('15/11/2022');
  });

  it('disponibiliza o HttpClient', () => {
    expect(TestBed.inject(HttpClient)).toBeTruthy();
  });

  it('aponta para a URL da API configurada no ambiente', () => {
    expect(TestBed.inject(API_BASE_URL)).toBe('http://localhost:5026');
  });
});
