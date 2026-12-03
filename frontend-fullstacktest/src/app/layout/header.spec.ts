import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Header } from './header';

describe('Header', () => {
  it('mostra o logo com link para a lista de investimentos', async () => {
    TestBed.configureTestingModule({ imports: [Header], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(Header);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    const link = element.querySelector('a');
    const logo = element.querySelector('img');
    expect(link?.getAttribute('href')).toBe('/');
    expect(logo?.getAttribute('src')).toBe('logo.svg');
    expect(logo?.getAttribute('alt')).toBe('Coderockr, ir para a lista de investimentos');
  });
});
