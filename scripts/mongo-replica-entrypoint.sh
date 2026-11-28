#!/bin/bash
set -euo pipefail
# Docker's original entrypoint initializes/authenticates the root user.
# Persist a private internal authentication key; never commit or print it.
key=/data/configdb/replica.key
if [[ ! -s "$key" ]]; then
    umask 077
    head -c 756 /dev/urandom | base64 | tr -d '\n' > "$key.tmp"
    mv "$key.tmp" "$key"
fi
chown mongodb:mongodb "$key"
chmod 400 "$key"
exec /usr/local/bin/docker-entrypoint.sh "$@"
