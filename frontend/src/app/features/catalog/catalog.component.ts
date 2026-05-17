import { AsyncPipe, CurrencyPipe } from '@angular/common';
import { Component } from '@angular/core';
import { catchError, map, of, startWith } from 'rxjs';
import { ApiService } from '../../core/api.service';

@Component({
  standalone: true,
  imports: [AsyncPipe, CurrencyPipe],
  template: `
    <section class="section-title">
      <div>
        <h1>Product catalog</h1>
        <p>Browse inventory and add items to an order.</p>
      </div>
    </section>

    @let state = products$ | async;
    @if (state?.loading) {
      <article class="card"><p class="muted">Loading catalog...</p></article>
    } @else if (state?.error) {
      <article class="card error"><p>{{ state?.error }}</p></article>
    }

    <div class="grid">
      @for (product of state?.products ?? []; track product.id) {
        <article class="card">
          <p class="muted">{{ product.category }}</p>
          <h2>{{ product.name }}</h2>
          <p class="metric">{{ product.price | currency: product.currency }}</p>
          <p class="muted">{{ product.stock }} units available</p>
          <button type="button" (click)="api.addToCart(product)">Add to cart</button>
        </article>
      }
    </div>
  `
})
export class CatalogComponent {
  readonly products$ = this.api.products().pipe(
    map(response => ({ products: response.data ?? [], loading: false, error: '' })),
    startWith({ products: [], loading: true, error: '' }),
    catchError(() => of({ products: [], loading: false, error: 'Catalog is temporarily unavailable.' }))
  );

  constructor(readonly api: ApiService) {}
}
