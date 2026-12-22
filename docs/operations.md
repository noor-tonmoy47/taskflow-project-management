# Operations

How to run TaskFlow on a server. The scripts have been rehearsed on a local machine. The server setup, GitHub deployment and off-server backup steps have not been used yet.

## Set up the server

You need a Linux VPS (2 GB of memory is a sensible start) and a domain with an A record pointing to it.

1. Install [Docker Engine](https://docs.docker.com/engine/install/) with the Compose plugin, and [rclone](https://rclone.org/install/).
2. Allow only ports 22, 80 and 443 through the firewall. Turn on automatic security updates.
3. Create a `deploy` user that can run Docker and signs in with an SSH key. Membership of the `docker` group is equivalent to root access, so protect this key.
4. Create `/opt/taskflow`, owned by `deploy`.
5. Copy `deploy/production.env.example` to `/opt/taskflow/.env`, fill it in and run `chmod 600 .env`.
6. Make the server able to read the container images. Either set both GitHub packages to public, or run `docker login ghcr.io` as `deploy` with a token that has only `read:packages`.

## Connect GitHub

Deployment is skipped until these exist under **Settings > Secrets and variables > Actions**.

| Kind | Name | Value |
|---|---|---|
| Variable | `DEPLOY_HOST` | Server name or address |
| Secret | `DEPLOY_SSH_KEY` | Private key of the `deploy` user, used only for this |
| Secret | `DEPLOY_KNOWN_HOSTS` | Output of `ssh-keyscan <host>`, after checking the fingerprint against the server |

## Deploy

Every push to `main` that passes CI is deployed automatically. To deploy by hand, use the full commit hash as the tag:

```sh
cd /opt/taskflow && ./deploy.sh <commit hash>
```

The script downloads the images, backs up the database, applies migrations, starts the new version and waits for it to be healthy. The site may be unavailable for a few seconds.

On the very first deployment, one "Failed executing DbCommand" log entry about `__migrations` is expected: the table does not exist until the first migration creates it.

If a step fails, the script stops:

| Failed step | State of the site |
|---|---|
| Download, backup or migration | The previous version is still running |
| Health check | The new version is running but not healthy. Roll back. |

## Roll back

```sh
./deploy.sh <previous commit hash>
```

This changes the application, not the database. It works because each migration must also work with the previous version. If a migration damaged data, restore a backup instead.

## Back up

`backup.sh` runs before each deployment. Schedule it nightly as well, with `crontab -e` as `deploy`:

```
15 2 * * * /opt/taskflow/backup.sh >> /opt/taskflow/backup.log 2>&1
```

Set up the off-server copy with `rclone config`, then set `BACKUP_REMOTE` in `.env`. Until then the script prints a warning. Local copies are kept for 7 days; set the retention of remote copies with the storage provider.

Backups contain personal data and the keys that protect sessions. Keep the storage private.

## Restore

`restore.sh` always restores into a new database, so the live one is never overwritten:

```sh
./restore.sh backups/taskflow-<time>.dump restored
```

Check the result, then switch to it. The old database is kept under another name:

```sh
docker compose -f compose.production.yaml stop api
docker compose -f compose.production.yaml exec postgres psql -U taskflow -d postgres \
  -c 'ALTER DATABASE taskflow RENAME TO taskflow_old' \
  -c 'ALTER DATABASE restored RENAME TO taskflow'
docker compose -f compose.production.yaml start api
```

On a replacement server, follow the setup steps, copy the dump over, run `docker compose -f compose.production.yaml up -d --wait postgres`, restore and rename as above, then deploy.

## Check health

| Check | How |
|---|---|
| The application responds | `https://<domain>/health/live` |
| It can reach the database | `https://<domain>/health/ready` |
| Logs, as JSON with trace IDs | `docker compose -f compose.production.yaml logs -f api` |

Traces are sent to an OpenTelemetry collector when `OTEL_EXPORTER_OTLP_ENDPOINT` is set for the API. No collector is part of the deployment.
