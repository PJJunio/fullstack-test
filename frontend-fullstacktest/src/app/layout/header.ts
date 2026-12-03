import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-header',
  imports: [RouterLink],
  template: `
    <header class="header">
      <a routerLink="/" class="header__home">
        <img src="logo.svg" alt="Coderockr, ir para a lista de investimentos" width="22" height="51" />
      </a>
    </header>
  `,
  styles: `
    .header {
      display: flex;
      justify-content: center;
      padding: 0.625rem 1rem;
      background: var(--color-surface);
      border-bottom: 1px solid var(--color-border);
    }

    .header__home {
      display: inline-flex;
      border-radius: var(--radius-control);
    }

    img {
      height: 2.25rem;
      width: auto;
    }
  `,
})
export class Header {}
