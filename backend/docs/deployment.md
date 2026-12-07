# Deploying the AUCA Exam Portal

The ASP.NET Core host runs next to one SQL Server database. The migration adds a separate Next.js process. See [migration routing](next-migration.md) before deploying the new frontend.

## What you need

* A Linux server with Docker, or any host that can run a container
* SQL Server 2019 or newer, either the one in `docker-compose.yml` or a managed database such as Azure SQL
* A domain name and a reverse proxy that handles HTTPS (Caddy or Nginx)
* An SMTP account for sending emails in a live deployment

For a Linux Docker host with a separate SQL Server, start with the [production Compose guide](../../deploy/README.md). The `backend/docker-compose.yml` file below is only a local demonstration.

## Try it with Docker Compose

```bash
export AUCA_BOOTSTRAP_PASSWORD='Choose a unique password before first start'
export AUCA_DEV_SQL_PASSWORD='Choose a different local SQL password'
docker compose --profile app up -d --build
```

Open http://localhost:8080 and sign in as `admin@auca.ac.rw` with the password you supplied. Compose publishes its HTTP and SQL ports on loopback only and requires a local SQL password. Set the variables in PowerShell with `$env:AUCA_BOOTSTRAP_PASSWORD = 'your unique password'` and `$env:AUCA_DEV_SQL_PASSWORD = 'a different local password'`. Remove the bootstrap value after creating the administrator. On an existing database, changing this variable does not reset any account.

## Settings

Pass settings as environment variables. A double underscore stands for a section, so `Email:Host` becomes `Email__Host`.

| Variable | Required | Purpose |
| --- | --- | --- |
| `ConnectionStrings__Default` | Yes | SQL Server connection string, for example `Server=db.example.ac.rw;Database=auca_exam_portal;User Id=portal;Password=...;Encrypt=True` |
| `Bootstrap__AdminEmail` | First start only | Email of the first administrator |
| `Bootstrap__AdminPassword` | First start only | Password of the first administrator. Remove it once the account exists |
| `Email__Host` | For live email delivery | SMTP server. When empty, queued emails remain pending; they are not marked sent |
| `Email__Port`, `Email__EnableSsl` | No | Defaults are 587 and true |
| `Email__UserName`, `Email__Password` | No | SMTP sign in |
| `Email__From` | No | Sender address, default `exams@auca.ac.rw` |
| `ReverseProxy__KnownProxies__0` | Behind a proxy on another machine | Address of the reverse proxy, for example `10.0.0.5`. Add `__1`, `__2` for more |
| `ReverseProxy__KnownNetworks__0` | Instead of the above | A network the proxy lives in, for example `172.16.0.0/12` for Docker's default networks |
| `SignIn__RequireTwoFactorForStaff` | No | `true` by default: administrators and the exam office must use two step sign in. Development sets it to `false` for the demo accounts |
| `ReverseProxy__AllowedHosts__0` | With the Next.js frontend | The public host name, for example `exams.example.ac.rw`. Redirects and transcript verification links use it. Without it they point at the backend's internal address |
| `AllowedHosts` | When the backend is reached directly | Actual portal host names separated by semicolons. Behind the Next.js frontend the backend receives its own internal host name, so keep the wildcard there and list public names in `ReverseProxy__AllowedHosts` instead |
| `DataProtection__KeysPath` | When moving hosts or running containers | Persistent directory holding the existing protected key ring |
| `DataProtection__ApplicationName` | When explicitly pinning the discriminator | Match the existing application discriminator to preserve sessions |
| `Results__CheckpointPath` | When moving hosts or running containers | Path to the result checkpoint file. Use persistent storage outside the web root and separate from SQL Server backups. The local default is `App_Data/results.checkpoint`. |

Mount persistent Data Protection storage before using a container with real students. The Compose file does this with the `dataprotection-keys` volume. Preserve the existing keys and discriminator; starting with an empty key ring signs users out. Restrict access to the runtime account. This Compose sample remains a local demonstration and does not provision a restricted production SQL login.

Use a dedicated production SQL login restricted to the portal database rather than the Compose `sa` account. In SSMS, as an administrator:

```sql
CREATE LOGIN auca_portal WITH PASSWORD = 'a long generated password';
USE auca_exam_portal;
CREATE USER auca_portal FOR LOGIN auca_portal;
ALTER ROLE db_owner ADD MEMBER auca_portal; -- the app applies its own migrations on start
```

`db_owner` is limited to this one database. The login cannot read other databases or change the server. Terminate HTTPS at the trusted proxy, reject unexpected Host values, discard visitor supplied forwarding headers, and expose only the proxy publicly. Configure these controls on the actual host before launch. The local assessment does not validate an undeployed production edge.

## What happens on start

Every start applies pending database migrations and adds any missing roles. If no administrator exists and the `Bootstrap` settings are present, it creates one. Nothing else is seeded outside Development, so no demo accounts or demo passwords can reach a real server.

At the first upgrade with external result verification, the portal checks the existing result chain before creating the checkpoint file. After registration, a missing or unreadable file blocks new marks, publication and new transcripts. Keep one checkpoint file per database and run one backend instance.

## Behind a reverse proxy

Run the container on port 8080 and let the proxy handle HTTPS. The app reads the `X-Forwarded-For` and `X-Forwarded-Proto` headers, so sign in limits and transcript checks see the real visitor and links in transcripts use `https`.

The app only believes these headers from a proxy it trusts, because any visitor can send them. A proxy on the same machine is trusted already. If the proxy runs on another machine or in another container, set `ReverseProxy__KnownProxies__0` to its address (or `ReverseProxy__KnownNetworks__0` to its network). Without this, every visitor looks like the proxy: too many failed sign ins anywhere would block everyone for 15 minutes.

### With the Next.js frontend

If all requests go through Next.js, the chain is HTTPS proxy, then Next.js, then the backend:

1. The HTTPS proxy is the only public port. It sets `X-Forwarded-For` and `X-Forwarded-Proto` (Caddy, Nginx with `$proxy_add_x_forwarded_for` and IIS ARR all do).
2. Next.js listens on `127.0.0.1:3000` with `PORTAL_BEHIND_PROXY=true` and `PORTAL_API_ORIGIN` set to the backend. Without `PORTAL_BEHIND_PROXY`, Next.js removes forwarded headers, and every visitor looks the same to the backend.
3. The backend listens on `127.0.0.1` only, with `ReverseProxy__AllowedHosts__0` set to the public host name.

Never expose Next.js or the backend port directly. A visitor who reaches Next.js with `PORTAL_BEHIND_PROXY=true` can choose the address the backend sees.

The [Linux Docker stack](../../deploy/README.md) instead routes API, Razor, asset and SignalR requests directly from Caddy to ASP.NET Core, while `/portal` and `/_next` go to Next.js. In that setup, `PORTAL_BEHIND_PROXY` remains unset.

A minimal Caddy configuration:

```
exams.example.ac.rw {
    request_body {
        max_size 2MB
    }
    reverse_proxy localhost:8080
}
```

### Limits at the proxy

The portal limits sign ins, answer saves, transcripts and searches itself, but only once a request has arrived. Floods of connections and connections that send one byte a minute must be stopped before that, at the proxy. With Nginx in front:

```nginx
limit_req_zone  $binary_remote_addr zone=portal:10m rate=20r/s;
limit_conn_zone $binary_remote_addr zone=perip:10m;

server {
    client_max_body_size  2m;
    client_header_timeout 10s;
    client_body_timeout   10s;
    send_timeout          30s;

    location / {
        limit_req  zone=portal burst=100 nodelay;
        limit_conn perip 50;
        proxy_set_header X-Forwarded-For   $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header Host              $host;
        proxy_pass http://127.0.0.1:3000;
    }

    location /hubs/ {
        proxy_http_version 1.1;
        proxy_set_header Upgrade    $http_upgrade;
        proxy_set_header Connection "upgrade";
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header Host       $host;
        proxy_pass http://127.0.0.1:3000;
    }
}
```

The per address numbers are generous on purpose: on campus many students share one address. If the campus uses one address for everyone, raise `rate` and `limit_conn` for that address, or put a service such as Cloudflare in front for large floods.

### Sign in on campus

Set the campus network under **Settings**, **Exam integrity**, **Campus network** (for example `10.20.0.0/16`, or the campus's public address as the portal sees it). Sign ins from there may fail 2,000 times in 15 minutes before the network is paused, instead of 50, because every student on campus shares that address. Each account is still paused after 5 wrong passwords from one network.

When more than 50 sign ins fail from one address in 15 minutes, or more than 500 across the portal in an hour, the portal writes a critical log line and a **SignInAttackSuspected** entry to the audit log.

## Backups

Results are protected against tampering, not against loss. Back up the database every day:

```bash
docker exec auca-exam-portal-db /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C \
  -Q "BACKUP DATABASE auca_exam_portal TO DISK = N'/var/opt/mssql/backup-$(date +%F).bak'"
```

The backup file stays inside the `sqlserver-data` volume; copy it off the server with `docker cp`. On a SQL Server you manage with SSMS, right click the database, then **Tasks**, then **Back Up**, or schedule a maintenance plan.

After restoring a backup, open **Record check** as the exam officer to confirm the results chain is intact.

## Before real students use it

* Check the grade bands in `src/AucaExamPortal.Domain/Results/GradeScale.cs` with the exam office. They follow the AUCA Academic Regulations (September 2023), which define no letter below C.
* Set real SMTP settings so students receive emails.
* Every administrator and exam officer sets up two step sign in on their first sign in (`SignIn__RequireTwoFactorForStaff` is on outside Development). Make sure they have a phone with an authenticator app and keep their recovery codes.
* Load test a full sitting before the first real exam: as many students as the largest exam, answers saved throughout, and everyone submitting in the last two minutes. `tests/security/portal-load.js` (k6) is the starting point; add answer saving and submission to it.
* Do not deploy or restart during an exam window. Saved answers are safe, but every student sees errors until the portal is back.
