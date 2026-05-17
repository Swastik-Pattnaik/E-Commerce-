import { Component, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from '../../core/api.service';

@Component({
  standalone: true,
  template: `
    <section class="section-title">
      <div>
        <h1>Checkout</h1>
        <p>Tokenized payment and provider abstractions keep sensitive card data outside the order service.</p>
      </div>
    </section>

    <form class="form" (submit)="submit($event)">
      <input aria-label="Customer ID" [value]="customerId()" (input)="customerId.set($any($event.target).value)" placeholder="Customer ID">
      <select aria-label="Currency" [value]="currency()" (change)="currency.set($any($event.target).value)">
        <option value="USD">USD</option>
        <option value="EUR">EUR</option>
        <option value="INR">INR</option>
      </select>
      @if (error()) {
        <p class="error-text">{{ error() }}</p>
      }
      <button type="submit" [disabled]="api.cart().length === 0 || submitting()">
        {{ submitting() ? 'Placing order...' : 'Place order' }}
      </button>
    </form>
  `
})
export class CheckoutComponent {
  readonly customerId = signal('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa');
  readonly currency = signal('USD');
  readonly submitting = signal(false);
  readonly error = signal('');

  constructor(readonly api: ApiService, private readonly router: Router) {}

  submit(event: Event) {
    event.preventDefault();
    this.submitting.set(true);
    this.error.set('');
    this.api.createOrder(this.customerId(), this.currency()).subscribe({
      next: response => {
        const orderId = response.data?.id;
        if (!orderId) {
          this.error.set('Order service returned an invalid response.');
          this.submitting.set(false);
          return;
        }

        this.api.clearCart();
        void this.router.navigate(['/orders', orderId]);
      },
      error: () => {
        this.error.set('Checkout failed. Inventory, payment, or order services may be unavailable.');
        this.submitting.set(false);
      }
    });
  }
}
