import http from 'k6/http';
import { check, sleep } from 'k6';

const base = __ENV.PORTAL_BASE || 'http://127.0.0.1:3001';
if (!/^http:\/\/(127\.0\.0\.1|localhost):\d+$/.test(base)) throw new Error('Only loopback targets are allowed.');
const holdSeconds = Number(__ENV.PORTAL_HOLD_SECONDS || 20);
if (!Number.isInteger(holdSeconds) || holdSeconds < 1 || holdSeconds > 120) throw new Error('Hold time must be between 1 and 120 seconds.');

export const options = {
  noCookiesReset: true,
  summaryTrendStats: ['avg', 'min', 'med', 'max', 'p(90)', 'p(95)', 'p(99)'],
  scenarios: {
    portal: {
      executor: 'ramping-vus',
      startVUs: 1,
      stages: [
        { duration: '15s', target: 10 },
        { duration: '20s', target: 25 },
        { duration: '20s', target: 50 },
        { duration: `${holdSeconds}s`, target: 50 },
        { duration: '10s', target: 0 },
      ],
      gracefulRampDown: '10s',
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    checks: ['rate>0.99'],
    'http_req_duration{phase:read}': ['p(95)<500', 'p(99)<1000'],
  },
};

// Each VU signs in independently. No credential or cookie is written to the result files.
let signedIn = false;
export default function () {
  if (!signedIn) {
    const csrf = http.get(`${base}/api/v1/auth/csrf`, { tags: { phase: 'login' } });
    const response = http.post(`${base}/api/v1/auth/login`, JSON.stringify({
      email: 'admin@auca.ac.rw', password: 'Admin@123', rememberMe: false,
    }), { headers: { 'Content-Type': 'application/json', RequestVerificationToken: csrf.json('token') },
      tags: { phase: 'login' } });
    signedIn = check(response, { 'login accepted': r => r.status === 204 });
    if (!signedIn) { sleep(1); return; }
  }
  const paths = ['/api/v1/courses', '/api/v1/courses/departments', '/api/v1/auth/session',
    '/api/v1/presentation', '/api/v1/branding', '/portal/admin/courses'];
  const responses = http.batch(paths.map(path => ({ method: 'GET', url: base + path,
    params: { tags: { phase: 'read', endpoint: path } } })));
  for (let i = 0; i < responses.length; i++) {
    check(responses[i], { [`${paths[i]} returns 200`]: r => r.status === 200 });
  }
  sleep(0.5);
}
