# =============================================================================
# Linux Sandbox  -  debian:12-slim
# A small, reset-anytime playground for CLI / bash / Linux-specific practice.
# Keeps: nginx, glances, htop, btop. Adds: starship prompt + native shell color.
# =============================================================================
FROM debian:12-slim

# Make apt non-interactive during build
ENV DEBIAN_FRONTEND=noninteractive

# -----------------------------------------------------------------------------
# 1) System packages
#    - Everything in ONE layer, cleaned in the SAME layer (keeps image slim).
#    - --no-install-recommends avoids dragging in optional extras.
# -----------------------------------------------------------------------------
RUN apt-get update && \
    apt-get install -y --no-install-recommends \
        # web server (existing use case)
        nginx \
        # editors
        nano \
        mc \
        # system monitors (you chose to keep all three)
        procps \
        htop \
        btop \
        # native shell niceties
        bash-completion \
        less \
        ca-certificates \
        # handy Linux-practice utilities (sockets / pipes / inspection)
        socat \
        netcat-openbsd \
        iproute2 \
        # needed to download starship + glances
        curl \
        python3 \
        python3-venv \
    && rm -rf /var/lib/apt/lists/*

# -----------------------------------------------------------------------------
# 2) micro editor (single static binary, your original choice)
# -----------------------------------------------------------------------------
RUN cd /tmp && curl -fsSL https://getmic.ro | bash && \
    mv micro /usr/local/bin/ && chmod +x /usr/local/bin/micro

# -----------------------------------------------------------------------------
# 3) starship prompt (single static binary; the "colorful CLI" you wanted)
# -----------------------------------------------------------------------------
RUN curl -fsSL https://starship.rs/install.sh | sh -s -- --yes

# -----------------------------------------------------------------------------
# 3b) glow - terminal markdown viewer (single static Go binary, no deps)
#     Usage: glow file.md   |   glow -p file.md  (pager mode)
#     Pinned for reproducible builds. To bump: change GLOW_VERSION and the URL
#     filename (assets are versioned, e.g. glow_2.1.1_Linux_x86_64.tar.gz).
# -----------------------------------------------------------------------------
ARG GLOW_VERSION=2.1.1
RUN curl -fsSL "https://github.com/charmbracelet/glow/releases/download/v${GLOW_VERSION}/glow_${GLOW_VERSION}_Linux_x86_64.tar.gz" \
        | tar xz -C /tmp --strip-components=1 "glow_${GLOW_VERSION}_Linux_x86_64/glow" && \
    mv /tmp/glow /usr/local/bin/ && chmod +x /usr/local/bin/glow

# -----------------------------------------------------------------------------
# 4) glances (web monitor) in an isolated venv so it never pollutes system python
#    Use the [web] extra (FastAPI + uvicorn) so 'glances -w' actually serves a
#    page on :61208. Plain 'glances' has no web server -> returns 404.
#    [web] is still far slimmer than the old [all] extra.
# -----------------------------------------------------------------------------
RUN python3 -m venv /opt/venv && \
    /opt/venv/bin/pip install --no-cache-dir 'glances[web]'
ENV PATH="/opt/venv/bin:$PATH"

# -----------------------------------------------------------------------------
# 5) Shell config (native color + starship) and sandbox folders
# -----------------------------------------------------------------------------
COPY config/bashrc /root/.bashrc
COPY config/starship.toml /root/.config/starship.toml

# Work areas. You bind-mount host folders over workspace/ and data/.
# scratch/ stays container-local: use it for FIFOs & sockets (see README).
RUN mkdir -p /root/workspace /root/data /root/scratch

# Clean nginx default page
RUN rm -f /var/www/html/index.nginx-debian.html
WORKDIR /root/workspace

# -----------------------------------------------------------------------------
# 6) Entrypoint
# -----------------------------------------------------------------------------
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh

# 80 = nginx, 61208 = glances web UI
EXPOSE 80 61208

ENTRYPOINT ["/entrypoint.sh"]
