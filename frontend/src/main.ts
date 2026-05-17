import { bootstrapApplication } from '@angular/platform-browser';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, Routes } from '@angular/router';
import { AppComponent } from './app/app.component';
import { authInterceptor } from './app/core/auth.interceptor';

const routes: Routes = [
  { path: '', loadComponent: () => import('./app/features/catalog/catalog.component').then(m => m.CatalogComponent) },
  { path: 'cart', loadComponent: () => import('./app/features/cart/cart.component').then(m => m.CartComponent) },
  { path: 'checkout', loadComponent: () => import('./app/features/checkout/checkout.component').then(m => m.CheckoutComponent) },
  { path: 'orders/:id', loadComponent: () => import('./app/features/order-tracking/order-tracking.component').then(m => m.OrderTrackingComponent) },
  { path: 'admin', loadComponent: () => import('./app/features/admin-dashboard/admin-dashboard.component').then(m => m.AdminDashboardComponent) }
];

bootstrapApplication(AppComponent, {
  providers: [
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor]))
  ]
}).catch(error => console.error(error));

