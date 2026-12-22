#!/usr/bin/env bash
# Dumps the database, copies the dump off the server and removes local dumps older than 7 days.
set -euo pipefail
cd "$(dirname "$0")"

mkdir -p backups
chmod 700 backups
file="backups/taskflow-$(date -u +%Y%m%dT%H%M%SZ).dump"

# Any valid value will do: this only runs a command in the existing database container.
export IMAGE_TAG=${IMAGE_TAG:-unused}
docker compose -f compose.production.yaml exec -T postgres pg_dump -U taskflow -Fc taskflow > "$file.partial"
mv "$file.partial" "$file"
echo "Saved $file"

remote=$(sed -n 's/^BACKUP_REMOTE=//p' .env)
if [[ $remote ]]; then
  rclone copy "$file" "$remote"
  echo "Copied to $remote"
else
  echo "WARNING: BACKUP_REMOTE is not set, so this backup exists only on this server." >&2
fi

find backups -name 'taskflow-*.dump' -mtime +7 -delete
