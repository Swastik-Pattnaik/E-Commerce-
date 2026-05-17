import { Component } from '@angular/core';

@Component({
  standalone: true,
  template: `
    <section class="section-title">
      <div>
        <h1>Admin analytics</h1>
        <p>Operational view for order volume, latency, revenue, and fulfillment health.</p>
      </div>
    </section>

    <div class="grid">
      <article class="card"><p class="muted">Orders today</p><p class="metric">1.24M</p></article>
      <article class="card"><p class="muted">Authorization rate</p><p class="metric">98.7%</p></article>
      <article class="card"><p class="muted">P95 checkout latency</p><p class="metric">182ms</p></article>
      <article class="card"><p class="muted">DLQ messages</p><p class="metric">42</p></article>
    </div>
  `
})
export class AdminDashboardComponent {}

