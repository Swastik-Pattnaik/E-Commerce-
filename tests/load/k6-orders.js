import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  scenarios: {
    checkout_flow: {
      executor: 'ramping-vus',
      stages: [
        { duration: '1m', target: 100 },
        { duration: '3m', target: 1000 },
        { duration: '1m', target: 0 }
      ]
    }
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500']
  }
};

const baseUrl = __ENV.BASE_URL || 'http://localhost:8080';

export default function () {
  const login = http.post(`${baseUrl}/auth/login`, JSON.stringify({
    email: 'demo@customer.local',
    password: 'local-demo-password'
  }), { headers: { 'Content-Type': 'application/json' } });

  check(login, { 'login 200': response => response.status === 200 });
  const token = login.json('data.accessToken');

  const order = http.post(`${baseUrl}/orders/orders`, JSON.stringify({
    customerId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
    currency: 'USD',
    items: [{ productId: '11111111-1111-1111-1111-111111111111', quantity: 1, unitPrice: 199.99 }]
  }), {
    headers: {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${token}`
    }
  });

  check(order, { 'order created': response => response.status === 201 });
  sleep(1);
}

