# Deploying the AUCA Exam Portal

The portal runs as one container next to one SQL Server database. This matches [decision 1](decisions/0001-modular-monolith.md): one app, one server.

## What you need

* A Linux server with Docker, or any host that can run a container
* SQL Server 2019 or newer, either the one in `docker-compose.yml` or a managed database such as Azure SQL
* A domain name and a reverse proxy that handles HTTPS (Caddy or Nginx)
* An SMTP account for sending emails (optional, see below)

## Try it with Docker Compose

```bash
docker compose --profile app up -d --build
```

Open http://localhost:8080 and sign in as `admin@auca.ac.rw` with the password set in `docker-compose.yml`. Change that password straight away under your name in the top bar.

## Settings

Pass settings as environment variables. A double underscore stands for a section, so `Email:Host` becomes `Email__Host`.

| Variable | Required | Purpose |
| --- | --- | --- |
| `ConnectionStrings__Default` | Yes | SQL Server connection string, for example `Server=db.example.ac.rw;Database=auca_exam_portal;User Id=portal;Password=...;Encrypt=True` |
| `Bootstrap__AdminEmail` | First start only | Email of the first administrator |
| `Bootstrap__AdminPassword` | First start only | Password of the first administrator. Remove it once the account exists |
| `Email__Host` | No | SMTP server. Leave empty to write emails to the log instead of sending them |
| `Email__Port`, `Email__EnableSsl` | No | Defaults are 587 and true |
| `Email__UserName`, `Email__Password` | No | SMTP sign in |
| `Email__From` | No | Sender address, default `exams@auca.ac.rw` |
| `ReverseProxy__KnownProxies__0` | Behind a proxy on another machine | Address of the reverse proxy, for example `10.0.0.5`. Add `__1`, `__2` for more |
| `ReverseProxy__KnownNetworks__0` | Instead of the above | A network the proxy lives in, for example `172.16.0.0/12` for Docker's default networks |

## What happens on start

Every start applies pending database migrations and adds any missing roles. If no administrator exists and the `Bootstrap` settings are present, it creates one. Nothing else is seeded outside Development, so no demo accounts or demo passwords can reach a real server.

## Behind a reverse proxy

Run the container on port 8080 and let the proxy handle HTTPS. The app reads the `X-Forwarded-For` and `X-Forwarded-Proto` headers, so sign in limits and transcript checks see the real visitor and links in transcripts use `https`.

The app only believes these headers from a proxy it trusts, because any visitor can send them. A proxy on the same machine is trusted already. If the proxy runs on another machine or in another container, set `ReverseProxy__KnownProxies__0` to its address (or `ReverseProxy__KnownNetworks__0` to its network). Without this, every visitor looks like the proxy: too many failed sign ins anywhere would block everyone for 15 minutes.

A minimal Caddy configuration:

```
exams.example.ac.rw {
    reverse_proxy localhost:8080
}
```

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
