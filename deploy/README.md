# Linux Docker deployment starter

This Compose stack runs the HTTPS edge, Next.js and ASP.NET Core on one Linux host. SQL Server is separate. Only ports 80 and 443 are published. The backend and frontend communicate on a private Docker network. Use a staging host first; this configuration has not been run in this checkout because Docker is unavailable here.

## Prepare the host

1. Point the public DNS name at the Linux host and open only TCP 80 and 443 to visitors. Allow the host to reach the external SQL Server and SMTP server. Restrict SQL access to this host.
2. Provision the external database and a dedicated portal login. It needs `db_owner` on the portal database while the app applies migrations on startup. Require a valid SQL Server TLS certificate and use `Encrypt=True;TrustServerCertificate=False` in the connection string.
3. Copy `.env.example` to `.env`, replace every example value, and restrict the file to the deployment account (`chmod 600 .env`). Do not commit it. Set a unique bootstrap password for first start; remove that value after the first administrator has changed the password.
4. Choose a stable `AUCA_DATA_PROTECTION_APPLICATION_NAME`. Preserve the existing value and the `dataprotection-keys` volume on upgrades. Migrating an existing installation may require its original key ring and discriminator.
5. Check that `172.30.51.0/24` does not overlap any network on the host. The Caddy container uses `172.30.51.2`, which is the only trusted proxy in the backend settings.
6. Preserve the `result-checkpoints` volume across deployments. It holds an independent record of the latest mark and must be kept separate from SQL Server backups. Restrict access to the portal account and authorized recovery operators.

Run from this directory:

```bash
docker compose --env-file .env -f compose.yml config
docker compose --env-file .env -f compose.yml up -d --build
docker compose --env-file .env -f compose.yml ps
```

`docker compose config` prints the resolved connection string and other secrets. Review it in a private terminal and do not save or share its output. Do not publish the backend or frontend ports. The Caddyfile sends `/portal`, `/_next` and the frontend icon to Next.js; all retained Razor, API, asset and SignalR routes go directly to ASP.NET Core. Caddy sets the client address, scheme and public host that the backend trusts. Next.js is not configured to trust visitor-supplied forwarding headers.

The frontend image embeds `http://web:8080` as its internal rewrite origin at build time. If the service name or routing changes, rebuild the frontend image. Before a release, pin the Caddy, Node and .NET base images to reviewed versions or digests and keep the previous images available for rollback.

## Verify on staging

- Confirm a valid HTTPS certificate, expected public host, HSTS and CSP headers, and that HTTP redirects to HTTPS.
- Check sign in, two-step sign in, account gate, API antiforgery, Razor pages, static assets and SignalR through the public URL. Check that direct access to the backend and frontend ports is unavailable.
- Run `python3 smoke.py https://your-staging-domain` for read-only routing and header checks. It does not replace signed-in workflow tests.
- Send a real SMTP notification and verify delivery. With no SMTP host, the outbox now keeps queued messages pending.
- Run the local security probes against an isolated staging fixture. Run a full exam load test with answer saves and final submission bursts before live sittings.
- Arrange external SQL backups to a location outside the database host. Rehearse restore to an isolated database, then verify the results record. Back up the Data Protection key volume separately.

## Upgrade and rollback

Avoid deployments during an exam window. Back up the external database and key volume, record the image versions, then deploy. The backend applies migrations on startup. Test the previous application image against a restored copy of the database before relying on rollback: a database migration may prevent an older image from running. If a release fails, keep the production database intact, restore the tested application/database pair according to the recovery plan, and verify sign in and result integrity.

Keep the newest checkpoint file when restoring SQL Server. Compare the restored database with that file in the exam office results record check. Any mismatch requires investigation before results can change or verify. An interrupted SQL commit can also leave the external checkpoint ahead. Preserve the file, the database, and the SQL transaction logs while investigating. Restore tests on isolated hosts should use a copy of the checkpoint file so the production volume stays available to the live portal.
