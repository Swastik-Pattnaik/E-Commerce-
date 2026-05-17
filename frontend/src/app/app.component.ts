import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="layout">
      <header class="topbar">
        <div class="brand">Ecommerce Ops</div>
        <nav class="nav" aria-label="Primary">
          <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Products</a>
          <a routerLink="/cart" routerLinkActive="active">Cart</a>
          <a routerLink="/checkout" routerLinkActive="active">Checkout</a>
          <a routerLink="/admin" routerLinkActive="active">Admin</a>
        </nav>
      </header>
      <main class="page">
        <router-outlet />
      </main>
    </div>
  `
})
export class AppComponent {}

