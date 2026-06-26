#!/bin/sh
set -e
: "${PORT:=8080}"

# The apt nginx (from the dockier-linux base) has no auto-templating like the
# official image, so we render the config ourselves. Only our vars are
# substituted; nginx's own $host/$uri/etc. are preserved.
envsubst '${PORT} ${WEB_HTTP} ${APISERVICE_HTTP}' \
    < /etc/nginx/templates/edge.conf.template \
    > /etc/nginx/conf.d/default.conf

# Start the glances web monitor in the background (proxied at /monitor).
glances -w -C /etc/glances/glances.conf >/tmp/glances.log 2>&1 &

echo "[edge] listen=${PORT}  web=${WEB_HTTP}  api=${APISERVICE_HTTP}  monitor=/monitor"
exec nginx -g 'daemon off;'
