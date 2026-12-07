# Rate limits, load and abuse

Date: 30 November 2026, commit `b71ebcb`. This looks at what happens when many people use the portal at once, when someone misuses it on purpose, and where the current limits have gaps. It was written from the code; nothing here was load tested. Security findings from reading and attacking the code are in [audit.md](audit.md).

## Status after the fixes

Everything in the priority list below was done in the commit after `b71ebcb`, except what needs a real server.

| Scenario | Status | What changed |
| --- | --- | --- |
| 1 Campus sign in | Fixed | Addresses inside the campus network from **Settings** allow 2,000 failed sign ins in 15 minutes instead of 50. The 5 per account limit still applies. More than 50 failures from one address, or 500 across the portal in an hour, writes a critical log line and a **SignInAttackSuspected** audit entry |
| 2 Answer saves | Fixed, load test still to do | 40 saves per student in 10 seconds. A refused save is retried by the exam room every few seconds, so nothing is lost. Submission is never limited. The load test needs a server sized like production |
| 3 Large requests | Fixed | Kestrel and form uploads refuse bodies over 2 MB. Checked live: a 3 MB sign in request gets 413 before it is read. deployment.md sets the same limit at the proxy |
| 4 Expensive pages | Fixed | Transcript downloads 10 a minute and search 30 a minute per person. Test: the 31st search in a minute gets 429 |
| 5 Flooding | Fixed | 500 flags per attempt, 2 appeals per student per exam, 240 extra minutes in total per attempt |
| 6 Password guessing | Fixed | Two step sign in (authenticator app) required for administrators and the exam office outside Development. Passwords with "AUCA", the person's own name or number, or a common word such as *Password@2026* are refused. Alerts as in scenario 1 |
| 7 Timing | Fixed | An unknown email checks a dummy password hash, so it takes as long as a real account |
| 8 Floods and slow connections | Fixed in the app and the bundled Caddy, flood protection still needs the network | Every request now counts toward 300 a minute per person and 1,200 a minute per address. deploy/Caddyfile drops connections that take over 10 seconds to send headers or 60 seconds to send a body, and closes idle ones after 2 minutes. A real flood must still be stopped before it reaches the server (campus firewall or a service such as Cloudflare) |
| 9 One server | Partly | Compose restarts the portal by itself. Running two copies is still not supported, and deployment.md says not to deploy during an exam |
| 10 Logs | Fixed | Compose keeps at most 5 log files of 20 MB |

Refused sign ins are logged but not written to the audit log, so a blocked attacker cannot fill it.

## What is limited today

| Where | Limit | Counted per | Notes |
| --- | --- | --- | --- |
| Failed sign ins | 50 in 15 minutes | Network address | Only failures count |
| Failed sign ins for one account | 5 in 10 minutes | Account and address together | Pauses that account on that network only |
| Account lockout | 20 wrong passwords, 10 minutes | Account | Any network. A password reset ends it |
| Integrity flags from the exam room | 20 in 10 seconds | Signed in student | Answer saves and submission are not limited |
| Verify page | 20 a minute | Network address | Public, no sign in |
| Answer text | 10,000 characters | Answer | Checked after the request is read |
| Logo upload | 1 MB | File | Administrators only |
| Invigilator warning | 250 characters | Message | Extra time is 1 to 120 minutes a time |
| Appeals | One open appeal | Student and exam | A new one can start as soon as one is decided |
| Every request | 300 a minute | Signed in person | Submission and the error page never count. Setting `RateLimits:PerPersonPerMinute` |
| Every request | 1,200 a minute | Network address, signed out | High enough for a campus behind one address. Setting `RateLimits:VisitorsPerAddressPerMinute` |
| Answer saves | 40 in 10 seconds | Signed in student | |
| Transcript download or view | 10 a minute | Signed in person | |
| New transcripts | 5 an hour | Signed in person | |
| Password change attempts | 5 in 15 minutes | Signed in person | |
| Search | 30 a minute | Signed in person | |
| Opening live connections | 20 a minute | Signed in person | |
| Open live connections | 10 at once | Signed in person | The 11th is closed straight away |
| Request size | 2 MB | Request | Kestrel and Caddy |

All limits live in the memory of one server process. They reset when the portal restarts and are not shared if two copies run.

## What had no limit

Every row in this table, written on 30 November, now has a limit (see the table above, and scenario 5 for appeals, flags and extra time).

| Where | Who can do it | What a script could do |
| --- | --- | --- |
| Answer saves | A student in an exam | Thousands of database writes a second, slowing the exam for everyone |
| Request size | Anyone, including signed out visitors | Requests up to 30 MB (the ASP.NET Core default) are read before any check, including the API sign in |
| Transcript PDF download | A student with a published result | Each download builds a PDF on the server's processor |
| Search | Anyone signed in | Each search scans courses, people and sessions with `Contains`, which cannot use an index |
| SignalR connections | Anyone signed in | Open hundreds of live connections, each holding memory |
| Appeals over time | A student | Appeal, wait for the decision, appeal again, without end |
| Integrity flags per attempt | A student | 7,200 flags an hour within the 20 per 10 seconds limit |
| Extra time in total | An invigilator | 120 minutes at a time, as often as they like (logged) |
| Logs | Anything that makes requests | Every request is logged to the console; Docker keeps console logs with no size limit by default |

## Scenarios

### 1. Exam start on campus: 300 students sign in in the same few minutes

**Risk: high.** On campus, every student usually reaches the internet through one shared address (NAT). The portal sees one address for the whole campus. The network limit then means:

* **By accident:** 50 mistyped passwords across the whole campus in 15 minutes pause sign in for every student on campus. With 300 students, a 15 percent typo rate is enough.
* **On purpose:** one student on the campus Wi-Fi types 50 wrong passwords and nobody on campus can sign in for 15 minutes. It needs no skill and leaves only a log line.

**Fix:** a setting listing campus networks (`SignIn:CampusNetworks`). For those addresses, use a much higher network limit (for example 2,000 in 15 minutes) and rely on the per account limit, which still works because it counts each account separately. Log a warning when any network passes 50, so the exam office sees an attack while it happens.

### 2. Everyone saving answers at once

**Risk: medium, capacity unknown.** The exam room saves typed answers 0.8 seconds after typing stops and choices immediately. 300 students produce a few hundred saves a second at most. Each save is one small update, which SQL Server handles easily on reasonable hardware. Nobody has measured it, though: the earlier k6 run did not include answer saving or a submission burst.

A student with a script, however, can save without pause. Nothing stops that, and every save is a database write that competes with everyone else's.

**Fix:** a generous per student limit on saves, for example 40 in 10 seconds. A person cannot reach it; a script can. The exam room already retries any failed save after 3, 6 and 12 seconds, so a refused save is retried and nothing is lost. Never limit **Submit**. Then load test a real sitting: 300 students, 60 minutes of saves, everyone submitting in the last two minutes, the timer worker submitting the rest.

### 3. Large requests

**Risk: medium.** ASP.NET Core reads up to 30 MB per request by default, and forms up to 128 MB in uploads. The API sign in reads the whole JSON body before checking anything, and it is open to everyone. A few dozen parallel 30 MB requests use gigabytes of memory.

**Fix:** set Kestrel's `MaxRequestBodySize` to 2 MB for the whole app (the largest real request is a 1 MB logo) and the form limits to match. Also set the same limit on the HTTPS proxy in front, so oversized requests never reach the app.

### 4. Expensive pages called in a loop

**Risk: low to medium.** Transcript downloads (PDF rendering), search and the Record check page cost far more than a normal page. Only signed in users can call them, and Record check is exam office only, but a student can still loop a transcript download or search.

**Fix:** per user limits: transcripts 10 a minute, search 30 a minute. Both are far above normal use.

### 5. Flooding the database and the invigilator

**Risk: low.** Flags are limited per student per 10 seconds but not per attempt, so a 3 hour exam allows over 20,000 flags from one student. Appeals can be repeated one after another.

**Fix:** cap flags at 500 per attempt (after that, record one "flag limit reached" flag and stop), and allow two appeals per student per exam.

### 6. Guessing passwords from many addresses

**Risk: medium for staff accounts.** An attacker with many addresses (a botnet or a few phones) can try one common password against every account: 5 tries per account per address, 50 per address. Student and staff emails follow public patterns. The password rules (8 characters, mixed) help, but people choose `Auca@2026`.

**Fix:**
* Two step sign in (an authenticator app) for administrators and the exam office. ASP.NET Core Identity supports it already.
* Reject the most common passwords and anything containing "auca" or the person's name.
* Alert when failed sign ins across all addresses pass a threshold, for example 500 an hour.

### 7. Telling real accounts from unknown ones by timing

**Risk: low.** For an unknown email the server answers at once. For a real one it checks the password hash, which takes tens of milliseconds. Someone measuring response times can tell which emails exist.

**Fix:** check a fixed dummy hash when the email is unknown, so both take the same time.

### 8. Traffic floods and slow connections

**Risk: medium, outside the app's control.** A flood of connections, or connections that send one byte a minute, use up the server long before any app limit applies. The rate limits above only run once a request has arrived.

**Fix:** handle this at the edge, in the HTTPS proxy or a service such as Cloudflare in front of it:
* Request rate limits per address, for example with nginx `limit_req`.
* Connection limits per address.
* Short header and body timeouts.

Kestrel's own timeouts help, but the edge is where floods should stop.

### 9. One server

**Risk: medium for availability.** Limits, the results chain lock and SignalR groups all live in one process, so the portal cannot run as two copies. A crash or a deployment during an exam stops every student until it restarts. Saved answers are safe in the database and the timer is kept by the server, but students see errors until it is back.

**Fix:** for now, never deploy during an exam window, and make the portal restart itself (Docker `restart: unless-stopped`). Running two copies would need shared limits (Redis), a SignalR backplane and a database lock for the results chain.

### 10. Logs filling the disk

**Risk: low.** Every request is logged, and Docker's default log driver keeps everything. A flood of requests also floods the disk.

**Fix:** in Compose, `logging: { driver: json-file, options: { max-size: "20m", max-file: "5" } }`.

## Not a problem

* **Cross site WebSocket hijacking of the monitor:** the sign in cookie is `SameSite=Lax`, so another site cannot open the live connection as the user.
* **Memory used by the sign in limits:** limits are stored per address and per account and address, and idle ones are removed. An attacker inventing emails is capped by the per address limit.
* **Verify code guessing:** 12 random characters at 20 tries a minute would take far longer than the age of the universe.
* **The timer:** the server owns the deadline, so changing the browser clock or blocking the timer worker does not give extra time. Saves after the deadline are refused.
* **One device per attempt:** opening the exam elsewhere ends the first device's session. Only someone with the student's password can do that.

## Priority

| Order | Change | Effort |
| --- | --- | --- |
| 1 | Campus network setting for the sign in limit, plus an alert (scenario 1) | Small |
| 2 | 2 MB request limit in Kestrel and the proxy (3) | Very small |
| 3 | Generous per student limit on answer saves (2) | Small |
| 4 | Load test a full sitting before the first real exam (2) | Half a day |
| 5 | Edge limits and timeouts in the HTTPS proxy (8) | Small, at deployment |
| 6 | Two step sign in for administrators and the exam office (6) | Medium |
| 7 | Limits on transcripts and search, caps on flags and appeals (4, 5) | Small |
| 8 | Same timing for unknown emails, log size limits, restart policy (7, 9, 10) | Very small |
