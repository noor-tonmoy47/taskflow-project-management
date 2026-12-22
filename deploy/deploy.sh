#!/usr/bin/env bash
# Deploys one version: ./deploy.sh <image tag>
set -euo pipefail
cd "$(dirname "$0")"

tag=${1:?Usage: ./deploy.sh <image tag>}
[[ $tag =~ ^[A-Za-z0-9._-]+$ ]] || { echo "Invalid tag: $tag" >&2; exit 1; }
compose() { docker compose -f compose.production.yaml "$@"; }

# The shell's IMAGE_TAG overrides .env, so nothing is recorded until the new version works.
export IMAGE_TAG=$tag
[[ ${SKIP_PULL:-} ]] || compose --profile tools pull --quiet
compose up -d --wait postgres
./backup.sh
compose run --rm migrate
compose up -d --wait --remove-orphans

sed -i "s/^IMAGE_TAG=.*/IMAGE_TAG=$tag/" .env
echo "Deployed $tag"
