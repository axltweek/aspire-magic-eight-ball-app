# =============================================================================
# Production image for the Vite/React frontend.
# Stage 1 builds the static site with Node; stage 2 serves it with nginx.
# The final image contains only nginx + the built files (no Node, no sources).
# =============================================================================

# ---- stage 1: build -------------------------------------------------------
FROM node:22-alpine AS build
WORKDIR /app
# copy lockfiles first so 'npm ci' is cached unless deps change
COPY package*.json ./
RUN npm ci
# copy the rest and build (tsc -b && vite build -> /app/dist)
COPY . .
RUN npm run build

# ---- stage 2: runtime -----------------------------------------------------
FROM nginx:1.27-alpine AS runtime
# our server config; nginx's entrypoint runs envsubst on *.template at start,
# substituting ${API_URL} and writing the result into /etc/nginx/conf.d/
COPY nginx.conf /etc/nginx/templates/default.conf.template
# the built static site
COPY --from=build /app/dist /usr/share/nginx/html
# /api proxy target. Aspire injects APISERVICE_HTTP=http://apiservice:${APISERVICE_PORT}
# into the web container, so the proxy always hits the API's real address+port.
# This ENV is only the standalone-run fallback; the compose value overrides it.
ENV APISERVICE_HTTP=http://apiservice:8080

# Runtime port. At deploy, Aspire's compose sets PORT (from the AppHost's
# WithHttpEndpoint) and overrides this. The ARG below is the standalone default
# and the SINGLE source for both ENV and EXPOSE -- no duplicated literal.
# Override at build with: docker build --build-arg PORT=xxxx
ARG PORT=8080
ENV PORT=${PORT}
EXPOSE ${PORT}
