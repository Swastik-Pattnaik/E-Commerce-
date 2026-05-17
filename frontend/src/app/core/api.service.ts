import { HttpClient } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { of, switchMap, tap } from 'rxjs';
import { environment } from './environment';

export interface Product {
  id: string;
  name: string;
  category: string;
  price: number;
  currency: string;
  stock: number;
}

export interface CartItem extends Product {
  quantity: number;
}

export interface ApiResponse<T> {
  data: T;
  error?: string;
  correlationId?: string;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  readonly cart = signal<CartItem[]>([]);

  constructor(private readonly http: HttpClient) {}

  products() {
    return this.http.get<ApiResponse<Product[]>>(`${environment.apiBaseUrl}/products/catalog`);
  }

  createOrder(customerId: string, currency: string) {
    const items = this.cart().map(item => ({
      productId: item.id,
      quantity: item.quantity,
      unitPrice: item.price
    }));

    return this.ensureDemoToken().pipe(
      switchMap(() => this.http.post<ApiResponse<{ id: string }>>(`${environment.apiBaseUrl}/orders/orders`, { customerId, currency, items }))
    );
  }

  addToCart(product: Product) {
    this.cart.update(items => {
      const existing = items.find(item => item.id === product.id);
      if (existing) {
        return items.map(item => item.id === product.id ? { ...item, quantity: item.quantity + 1 } : item);
      }

      return [...items, { ...product, quantity: 1 }];
    });
  }

  clearCart() {
    this.cart.set([]);
  }

  private ensureDemoToken() {
    const existing = localStorage.getItem('access_token');
    if (existing) {
      return of(existing);
    }

    return this.http.post<ApiResponse<{ accessToken: string }>>(`${environment.apiBaseUrl}/auth/login`, {
      email: 'demo@customer.local',
      password: 'local-demo-password'
    }).pipe(
      tap(response => localStorage.setItem('access_token', response.data.accessToken)),
      switchMap(response => of(response.data.accessToken))
    );
  }
}
