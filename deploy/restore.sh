#!/usr/bin/env bash
# Restores a dump into a NEW database, leaving the live one untouched: ./restore.sh <dump file> <new database name>
set -euo pipefail
cd "$(dirname "$0")"

file=${1:?Usage: ./restore.sh <dump file> <new database name>}
database=${2:?Usage: ./restore.sh <dump file> <new database name>}
export IMAGE_TAG=${IMAGE_TAG:-unused}
compose() { docker compose -f compose.production.yaml "$@"; }

compose exec -T postgres createdb -U taskflow "$database"
compose exec -T postgres pg_restore -U taskflow -d "$database" --exit-on-error < "$file"
echo "Restored $file into database $database"
