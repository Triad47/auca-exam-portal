import http from 'k6/http';
import ws from 'k6/ws';
import { check } from 'k6';

export const options = { vus: 1, iterations: 6, thresholds: { checks: ['rate==1'] } };
const base = 'http://127.0.0.1:52874';
const roles = [
  ['student', 'Student@123'], ['lecturer', 'Lecturer@123'], ['invigilator', 'Invig@123'],
  ['officer', 'Officer@123'], ['moderator', 'Moderator@123'], ['admin', 'Admin@123'],
];

export default function () {
  const [role, password] = roles[__ITER];
  const token = http.get(`${base}/api/v1/auth/csrf`).json('token');
  const login = http.post(`${base}/api/v1/auth/login`, JSON.stringify({
    email: `${role}@auca.ac.rw`, password, rememberMe: false,
  }), { headers: { 'Content-Type': 'application/json', RequestVerificationToken: token } });
  check(login, { [`${role} login`]: r => r.status === 204 });
  const negotiate = http.post(`${base}/hubs/exam-monitoring/negotiate?negotiateVersion=1`, null);
  check(negotiate, { [`${role} negotiation`]: r => r.status === 200 });
  const cookies = Object.entries(http.cookieJar().cookiesForURL(base))
    .map(([name, values]) => `${name}=${values[0]}`).join('; ');
  let ready = false;
  let denied = 0;
  let disclosed = false;
  const response = ws.connect('ws://127.0.0.1:52874/hubs/exam-monitoring?id=' +
    encodeURIComponent(negotiate.json('connectionToken')), { headers: { Cookie: cookies } }, socket => {
    socket.on('open', () => socket.send('{"protocol":"json","version":1}\u001e'));
    socket.on('message', message => {
      for (const frame of message.split('\u001e').filter(Boolean)) {
        const event = JSON.parse(frame);
        if (!ready && !event.type && !event.error) {
          ready = true;
          socket.send(JSON.stringify({ type: 1, invocationId: '1', target: 'JoinSession', arguments: [2147483647] }) + '\u001e');
          socket.send(JSON.stringify({ type: 1, invocationId: '2', target: 'JoinAttempt', arguments: [2147483647, 'forged'] }) + '\u001e');
        } else if (event.type === 3) {
          if (event.error) denied++;
          else disclosed = true;
          if (denied === 2 || disclosed) socket.close();
        } else if (event.type === 1) disclosed = true;
      }
    });
    socket.setTimeout(() => socket.close(), 5000);
  });
  check(response, { [`${role} socket connected`]: r => r.status === 101 });
  check(null, { [`${role} invalid session and attempt rejected`]: () => denied === 2 && !disclosed });
}
