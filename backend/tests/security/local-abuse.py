"""Exercise repeated writes and credential spraying on the disposable local database."""
import argparse
import concurrent.futures
import importlib.util
import json
import uuid
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--output', required=True)
args = parser.parse_args()
spec = importlib.util.spec_from_file_location('probes', Path(__file__).with_name('local-probes.py'))
probes = importlib.util.module_from_spec(spec)
spec.loader.exec_module(probes)
base = 'http://127.0.0.1:3001'
admin = probes.Browser(base)
assert admin.login('admin@auca.ac.rw', 'Admin@123')[0] == 204
token = admin.token()
before = json.loads(admin.request('/api/v1/courses')[2])['totalCount']
statuses = []
for _ in range(20):
    course = dict(departmentId=1, code='RACE' + uuid.uuid4().hex[:8], title='Concurrent write probe', credits=3)

    def create(_):
        browser = probes.Browser(base)
        for cookie in admin.cookies:
            browser.cookies.set_cookie(cookie)
        return browser.request('/api/v1/courses', 'POST', course, {'RequestVerificationToken': token})[0]

    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        pair = sorted(pool.map(create, range(2)))
    assert pair == [201, 422], pair
    statuses.append(pair)
after = json.loads(admin.request('/api/v1/courses')[2])['totalCount']
assert after - before == 20

student = probes.Browser(base)
anonymous_token = student.token()
response = student.request('/api/v1/auth/login', 'POST', dict(email='student@auca.ac.rw',
    password='Student@123', roles=['Administrator'], isAdmin=True, rememberMe=False),
    {'RequestVerificationToken': anonymous_token})
assert response[0] == 204
roles = json.loads(student.request('/api/v1/auth/session')[2])['roles']
assert roles == ['Student'], roles
response = student.request('/api/v1/auth/logout', 'POST', headers={'RequestVerificationToken': anonymous_token})
assert response[0] == 400
assert student.request('/api/v1/auth/session')[0] == 200
student_token = student.token()
flags = [student.request('/Student/Attempt/1?handler=RecordIntegrityEvent', 'POST', dict(
    examSessionId=1, attemptId=1, sessionToken='forged', eventType=1, details='Bounded rate probe'),
    {'RequestVerificationToken': student_token})[0] for _ in range(21)]
assert flags[:20] == [400] * 20 and flags[-1] == 429, flags
save_status = student.request('/Student/Attempt/2147483647?handler=SaveAnswer', 'POST', dict(
    attemptId=2147483647, sessionToken='forged'), {'RequestVerificationToken': student_token})[0]
submit_status = student.request('/Student/Attempt/2147483647?handler=Submit', 'POST', dict(
    attemptId=2147483647, sessionToken='forged'), {'RequestVerificationToken': student_token})[0]
assert save_status == submit_status == 400

# Run last: exhausting the local network limit intentionally prevents further sign ins in this process.
attacker = probes.Browser(base)
csrf = attacker.token()
spray = [attacker.request('/api/v1/auth/login', 'POST', dict(
    email=f'absent{index}@example.invalid', password='Invalid@123', rememberMe=False),
    {'RequestVerificationToken': csrf})[0] for index in range(52)]
assert spray[:50] == [401] * 50, spray
assert spray[50:] == [429, 429], spray
report = dict(duplicatePairs=statuses, rowsAdded=after-before,
              privilegeInjectionRejected=True, csrfIdentityBindingEnforced=True,
              integrityBurst=dict(refused=flags.count(400), throttled=flags.count(429),
                                  answerSaveStatus=save_status, submissionStatus=submit_status),
              credentialSpray=dict(attempts=52, unauthorized=spray.count(401), throttled=spray.count(429)))
Path(args.output).write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps(report))
