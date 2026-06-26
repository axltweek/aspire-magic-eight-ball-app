#!/bin/bash
# Sandbox entrypoint: start the background services, then stay alive so you
# can attach with:  docker exec -it sandbox bash
set -e

# Start nginx directly (no sysvinit 'service' needed on slim images).
# It daemonizes by default and serves /var/www/html on port 80.
nginx

# Start glances web UI on :61208 in the background.
glances -w &

echo "Services up: nginx (:80), glances web (:61208)."
echo "Attach a shell with:  docker exec -it sandbox bash"

# Keep the container running.
tail -f /dev/null
