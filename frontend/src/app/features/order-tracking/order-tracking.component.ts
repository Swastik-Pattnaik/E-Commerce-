import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../core/environment';

@Component({
  standalone: true,
  template: `
    <section class="section-title">
      <div>
        <h1>Order tracking</h1>
        <p>Realtime status stream for order {{ orderId }}</p>
      </div>
    </section>

    <article class="card">
      <p class="muted">Connection</p>
      <p class="metric">{{ status() }}</p>
      @if (latestUpdate()) {
        <ol class="timeline">
          @for (item of timeline(); track item.status) {
            <li>
              <strong>{{ item.status }}</strong>
              <span>{{ item.detail }}</span>
            </li>
          }
        </ol>
        <pre>{{ latestUpdate() }}</pre>
      }
    </article>
  `
})
export class OrderTrackingComponent implements OnInit, OnDestroy {
  readonly orderId = this.route.snapshot.paramMap.get('id') ?? '';
  readonly status = signal('Connecting');
  readonly latestUpdate = signal('');
  readonly timeline = signal<Array<{ status: string; detail: string }>>([]);
  private connection?: signalR.HubConnection;

  constructor(private readonly route: ActivatedRoute) {}

  ngOnInit() {
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(`${environment.signalRBaseUrl}/hubs/orders`)
      .withAutomaticReconnect()
      .build();

    this.connection.on('orderUpdated', update => {
      this.latestUpdate.set(JSON.stringify(update, null, 2));
      this.status.set(update.status ?? 'Updated');
      this.timeline.set([
        { status: 'Created', detail: 'Order accepted and inventory reserved.' },
        { status: update.status ?? 'Updated', detail: 'Latest status received from realtime stream.' }
      ]);
    });

    this.connection.start()
      .then(() => this.connection?.invoke('TrackOrder', this.orderId))
      .then(() => this.status.set('Subscribed'))
      .catch(() => this.status.set('Disconnected'));
  }

  ngOnDestroy() {
    void this.connection?.stop();
  }
}
