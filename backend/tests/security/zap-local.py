"""Run a bounded ZAP assessment against the isolated local portal only."""
import argparse
import importlib.util
import json
import re
import time
import urllib.parse
import urllib.request
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--output', required=True)
args = parser.parse_args()
output = Path(args.output)
output.mkdir(parents=True, exist_ok=True)
base = 'http://127.0.0.1:3001'
api = 'http://127.0.0.1:52875'


def zap(component, kind, operation, **parameters):
    parameters['apikey'] = 'local-assessment-only'
    encoded = urllib.parse.urlencode(parameters).encode()
    with urllib.request.urlopen(api + f'/JSON/{component}/{kind}/{operation}/', encoded, timeout=30) as response:
        result = json.load(response)
    if 'code' in result:
        raise RuntimeError(result)
    return result


spec = importlib.util.spec_from_file_location('probes', Path(__file__).with_name('local-probes.py'))
probes = importlib.util.module_from_spec(spec)
spec.loader.exec_module(probes)
browser = probes.Browser(base)
assert browser.login('admin@auca.ac.rw', 'Admin@123')[0] == 204
cookie = '; '.join(f'{c.name}={c.value}' for c in browser.cookies)

# Seed authenticated requests explicitly. Scope excludes mutation handlers and unrelated local services.
paths = ['/api/v1/courses?page=1', '/api/v1/courses/1', '/api/v1/courses/departments',
         '/api/v1/auth/session', '/api/v1/presentation', '/api/v1/branding',
         '/portal/sign-in?returnUrl=%2Fportal%2Fadmin%2Fcourses', '/portal/admin/courses',
         '/portal/admin/courses/create', '/Admin/Courses', '/Student/Results', '/css/tokens.css']
zap('core', 'action', 'newSession', overwrite='true')
context = zap('context', 'action', 'newContext', contextName='Local portal')['contextId']
zap('context', 'action', 'includeInContext', contextName='Local portal',
    regex=re.escape(base) + r'/(api/v1/(courses.*|branding)|portal/.*)')
seed_statuses = []
for path in paths:
    response = zap('core', 'action', 'sendRequest', request=(
        f'GET {base}{path} HTTP/1.1\r\nHost: 127.0.0.1:3001\r\nCookie: {cookie}\r\nAccept: */*\r\n\r\n'),
        followRedirects='false')
    message = response['sendRequest'][0]
    seed_statuses.append(dict(path=path, status=message['responseHeader'].split('\r\n')[0]))

rule_ids = '6,40012,40018,40027,90019,90020,90035'
zap('ascan', 'action', 'disableAllScanners')
zap('ascan', 'action', 'enableScanners', ids=rule_ids)
zap('ascan', 'action', 'setOptionMaxRuleDurationInMins', Integer='1')
zap('ascan', 'action', 'setOptionMaxScanDurationInMins', Integer='3')
scans = []
for path in ['/api/v1/courses?page=1', '/api/v1/courses/1',
             '/portal/sign-in?returnUrl=%2Fportal%2Fadmin%2Fcourses']:
    scan_id = zap('ascan', 'action', 'scan', url=base + path, recurse='false',
                  inScopeOnly='true', contextId=context)['scan']
    scans.append(dict(id=scan_id, path=path))
started = time.monotonic()
while True:
    statuses = [int(zap('ascan', 'view', 'status', scanId=s['id'])['status']) for s in scans]
    print('Active scan progress: ' + ', '.join(map(str, statuses)), flush=True)
    if all(status == 100 for status in statuses):
        break
    if time.monotonic() - started > 220:
        zap('ascan', 'action', 'stopAllScans')
        raise RuntimeError('Scan time limit exceeded; inspect partial results.')
    time.sleep(5)
for _ in range(20):
    if int(zap('pscan', 'view', 'recordsToScan')['recordsToScan']) == 0:
        break
    time.sleep(1)
alerts = zap('core', 'view', 'alerts', baseurl=base, start=0, count=10000)['alerts']
# Omit raw messages, cookies, token evidence and student content from exported results.
safe = [{key: alert.get(key) for key in (
    'pluginId', 'name', 'risk', 'confidence', 'url', 'param', 'description', 'solution', 'reference')}
    for alert in alerts]
report = dict(version=zap('core', 'view', 'version')['version'], ruleIds=rule_ids,
              authenticatedSeeds=seed_statuses, scans=scans,
              progress=statuses, alerts=safe,
              scanDetails=[zap('ascan', 'view', 'scanProgress', scanId=s['id']) for s in scans])
(output / 'zap-results.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps(dict(alerts=len(safe), risks={risk: sum(a['risk'] == risk for a in safe)
    for risk in ['High', 'Medium', 'Low', 'Informational']})), flush=True)
