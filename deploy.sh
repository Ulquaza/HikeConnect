#!/usr/bin/env bash
set -euo pipefail

REPO_DIR="${REPO_DIR:-/home/ulquaza/HikeConnect}"
cd "$REPO_DIR"

wait_for_url() {
    local name="$1"
    local url="$2"
    local attempts="${3:-60}"

    for _ in $(seq 1 "$attempts"); do
        if curl -fsS --max-time 5 "$url" >/dev/null 2>&1; then
            echo "==> $name: OK"
            return 0
        fi
        sleep 2
    done

    echo "==> $name: FAILED ($url)" >&2
    return 1
}

echo "==> Pull latest"
git pull --ff-only

if [ -n "$(docker compose ps -q db 2>/dev/null || true)" ]; then
    echo "==> Backup database before deploy"
    bash deploy/backup-db.sh
fi

echo "==> Recreate HikeConnect stack"
docker compose up -d --build --remove-orphans

echo "==> Ensure Twenty .env exists"
if [ ! -f deploy/twenty/.env ]; then
    cp deploy/twenty/.env.example deploy/twenty/.env
    echo "deploy/twenty/.env created. Fill secrets and rerun script."
    exit 1
fi

echo "==> Wait for HikeConnect"
wait_for_url "WebApp" "http://127.0.0.1:9011/"
wait_for_url "WebApp API proxy" "http://127.0.0.1:9011/api/trip"

echo "==> Start/Update Twenty stack"
if ! docker compose -f deploy/twenty/docker-compose.yml --env-file deploy/twenty/.env up -d; then
    echo "==> Twenty start did not finish cleanly, waiting for health and retrying"
    wait_for_url "Twenty host health" "http://127.0.0.1:3000/healthz" 120
    docker compose -f deploy/twenty/docker-compose.yml --env-file deploy/twenty/.env up -d
fi

echo "==> Wait for Twenty"
wait_for_url "Twenty host health" "http://127.0.0.1:3000/healthz"

docker run --rm --network hike_net curlimages/curl:8.8.0 -fsS http://server:3000/healthz >/dev/null \
    && echo "==> Twenty internal health (hike_net): OK"

echo "Done."
