#!/usr/bin/env bash
set -euo pipefail

REPO_DIR="${REPO_DIR:-$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)}"
BACKUP_DIR="${BACKUP_DIR:-$REPO_DIR/backups}"
RETENTION_DAYS="${BACKUP_RETENTION_DAYS:-14}"

cd "$REPO_DIR"

if [ ! -f .env ]; then
    echo "Missing .env in $REPO_DIR" >&2
    exit 1
fi

mkdir -p "$BACKUP_DIR"

STAMP="$(date +%Y%m%d-%H%M%S)"
FILE="$BACKUP_DIR/hikeconnect-$STAMP.sql.gz"

docker compose exec -T db sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB"' | gzip > "$FILE"
echo "Backup created: $FILE"

find "$BACKUP_DIR" -maxdepth 1 -type f -name 'hikeconnect-*.sql.gz' -mtime +"$RETENTION_DAYS" -delete
echo "Removed backups older than $RETENTION_DAYS days."
