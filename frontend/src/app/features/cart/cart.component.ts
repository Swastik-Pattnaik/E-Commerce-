import { CurrencyPipe } from '@angular/common';
import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';

@Component({
  standalone: true,
  imports: [CurrencyPipe, RouterLink],
  template: `
    <section class="section-title">
      <div>
        <h1>Cart</h1>
        <p>{{ api.cart().length }} line items ready for checkout.</p>
      </div>
      <a routerLink="/checkout"><button type="button" [disabled]="api.cart().length === 0">Checkout</button></a>
    </section>

    <table class="table">
      <thead>
        <tr><th>Product</th><th>Qty</th><th>Unit</th><th>Total</th></tr>
      </thead>
      <tbody>
        @for (item of api.cart(); track item.id) {
          <tr>
            <td>{{ item.name }}</td>
            <td>{{ item.quantity }}</td>
            <td>{{ item.price | currency: item.currency }}</td>
            <td>{{ item.price * item.quantity | currency: item.currency }}</td>
          </tr>
        }
      </tbody>
    </table>
    <p class="metric">Total {{ total() | currency: 'USD' }}</p>
  `
})
export class CartComponent {
  readonly total = computed(() => this.api.cart().reduce((sum, item) => sum + item.price * item.quantity, 0));

  constructor(readonly api: ApiService) {}
}

