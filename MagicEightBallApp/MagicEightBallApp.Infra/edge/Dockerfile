# The edge gateway IS your custom Linux distro (nginx + your tooling), specialized.
# Build the base first:  ./build-base.ps1   (builds linux-base:latest from MagicEightBallApp.Infra/base)
FROM linux-base:latest
ENV DEBIAN_FRONTEND=noninteractive

# gettext-base = envsubst (to render the config from Aspire-injected env vars).
# Also drop the distro's default nginx site so only our edge config is live.
RUN apt-get update \
 && apt-get install -y --no-install-recommends gettext-base \
 && rm -rf /var/lib/apt/lists/* \
 && rm -f /etc/nginx/sites-enabled/default

COPY nginx.conf.template /etc/nginx/templates/edge.conf.template
COPY glances.conf /etc/glances/glances.conf
COPY entrypoint.sh /edge-entrypoint.sh
RUN chmod +x /edge-entrypoint.sh

# Aspire overrides PORT at run; this is the standalone default.
ENV PORT=8080
EXPOSE 8080

ENTRYPOINT ["/edge-entrypoint.sh"]
