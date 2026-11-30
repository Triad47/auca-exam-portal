"""Bounded HTTP security checks for an isolated local portal database."""
import argparse
import concurrent.futures
import http.cookiejar
import json
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from pathlib import Path


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, request, fp, code, message, headers, new_url):
        return None


class Browser:
    def __init__(self, base):
        self.base = base
        self.cookies = http.cookiejar.CookieJar()
        self.client = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self.cookies), NoRedirect())

    def request(self, path, method='GET', body=None, headers=None):
        headers = dict(headers or {})
        if isinstance(body, dict):
            body = json.dumps(body).encode()
            headers.setdefault('Content-Type', 'application/json')
        request = urllib.request.Request(self.base + path, data=body, headers=headers, method=method)
        started = time.perf_counter()
        try:
            response = self.client.open(request, timeout=20)
        except urllib.error.HTTPError as error:
            response = error
        content = response.read().decode(errors='replace')
        return response.code, {name.lower(): value for name, value in response.headers.items()}, content, (time.perf_counter() - started) * 1000

    def token(self):
        return json.loads(self.request('/api/v1/auth/csrf')[2])['token']

    def login(self, email, password):
        return self.request('/api/v1/auth/login', 'POST',
                            dict(email=email, password=password, rememberMe=False),
                            {'RequestVerificationToken': self.token()})


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--base', default='http://127.0.0.1:3001')
    parser.add_argument('--output', required=True)
    args = parser.parse_args()
    if urllib.parse.urlparse(args.base).hostname not in ('127.0.0.1', 'localhost'):
        raise SystemExit('Only loopback targets are allowed.')
    findings = []

    def check(name, response, expected, predicate=lambda response: True):
        passed = response[0] in expected and predicate(response)
        findings.append(dict(check=name, passed=passed, status=response[0],
                             expected=expected, milliseconds=round(response[3], 2)))
        print(f'{"PASS" if passed else "FAIL"} {name}: {response[0]}', flush=True)

    anonymous = Browser(args.base)
    for path in ('/api/v1/auth/session', '/api/v1/courses', '/api/v1/presentation', '/api/openapi/v1.json'):
        check('anonymous ' + path, anonymous.request(path), [401])
    for role, password in [('student', 'Student@123'), ('lecturer', 'Lecturer@123'),
                           ('officer', 'Officer@123'), ('moderator', 'Moderator@123'),
                           ('invigilator', 'Invig@123')]:
        browser = Browser(args.base)
        check(role + ' sign in', browser.login(role + '@auca.ac.rw', password), [204])
        for path in ('/api/v1/courses', '/api/v1/courses/1', '/api/v1/courses/departments', '/api/openapi/v1.json'):
            check(role + ' forbidden ' + path, browser.request(path), [403])
        check(role + ' cannot create', browser.request('/api/v1/courses', 'POST',
              dict(departmentId=1, code='NOACCESS', title='Denied', credits=3),
              {'RequestVerificationToken': browser.token()}), [403])
        if role == 'student':
            check('retained student results', browser.request('/Student/Results'), [200])
            check('retained admin role boundary', browser.request('/Admin/Courses'), [302],
                  lambda r: '/Account/AccessDenied' in r[1].get('location', ''))

    admin = Browser(args.base)
    check('admin sign in', admin.login('admin@auca.ac.rw', 'Admin@123'), [204])
    token = admin.token()
    course = dict(departmentId=1, code='PROBE' + uuid.uuid4().hex[:8], title='Security probe', credits=3)
    for name, header in [('missing csrf', {}), ('invalid csrf', {'RequestVerificationToken': 'forged'}),
                         ('foreign csrf', {'RequestVerificationToken': anonymous.token()})]:
        check(name, admin.request('/api/v1/courses', 'POST', course, header), [400])
    for value in ('0', '-1', '2147483647', '85899346', 'abc', "1%27%20OR%201=1--"):
        check('page boundary ' + value, admin.request('/api/v1/courses?page=' + value), [200, 400])
    for body in (b'{', b'null', b'[]'):
        check('malformed json ' + body.decode(), admin.request('/api/v1/courses', 'POST', body,
              {'Content-Type': 'application/json', 'RequestVerificationToken': token}), [400])
    check('wrong content type', admin.request('/api/v1/courses', 'POST', b'code=attack',
          {'Content-Type': 'text/plain', 'RequestVerificationToken': token}), [415])
    check('oversized login', anonymous.request('/api/v1/auth/login', 'POST',
          dict(email='a@b.test', password='x' * 100000),
          {'RequestVerificationToken': anonymous.token()}), [400, 413])
    check('cross origin preflight', anonymous.request('/api/v1/courses', 'OPTIONS', headers={
          'Origin': 'https://attacker.invalid', 'Access-Control-Request-Method': 'POST'}), [200, 204, 401, 404, 405],
          lambda r: 'access-control-allow-origin' not in r[1])
    for path in ('/api/v1/no-operation', '/api/v1/courses/2147483647'):
        check('unknown resource ' + path, admin.request(path), [404],
              lambda r: 'Exception' not in r[2] and 'StackTrace' not in r[2])
    forged = Browser(args.base)
    check('forged cookie', forged.request('/api/v1/auth/session', headers={
          'Cookie': '.AspNetCore.Identity.Application=forged'}), [401])
    check('public branding privacy', anonymous.request('/api/v1/branding'), [200],
          lambda r: set(json.loads(r[2])) == {'institutionName', 'shortName', 'logoUrl'})
    # Two simultaneous commands should yield one creation and one ordinary conflict, never a server error.
    def create(_):
        browser = Browser(args.base)
        for cookie in admin.cookies:
            browser.cookies.set_cookie(cookie)
        return browser.request('/api/v1/courses', 'POST', course, {'RequestVerificationToken': token})
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        responses = list(pool.map(create, range(2)))
        for index, response in enumerate(responses):
            check('duplicate creation ' + str(index), response, [201, 422, 409])
        check('exactly one duplicate command succeeds', responses[0], [201, 422, 409],
              lambda r: sorted(response[0] for response in responses) == [201, 422])
    check('protected logout', admin.request('/api/v1/auth/logout', 'POST', headers={
          'RequestVerificationToken': token}), [204])
    check('logged out session', admin.request('/api/v1/auth/session'), [401])
    report = dict(base=args.base, checks=findings, passed=sum(r['passed'] for r in findings),
                  failed=sum(not r['passed'] for r in findings))
    Path(args.output).write_text(json.dumps(report, indent=2), encoding='utf-8')
    raise SystemExit(1 if report['failed'] else 0)


if __name__ == '__main__':
    main()
