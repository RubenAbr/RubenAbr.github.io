# Fase 1: React-productiebuild maken met Node
FROM node:22-alpine AS build
WORKDIR /app
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# Fase 2: Nginx levert de gebouwde bestanden en stuurt /api door naar de API
FROM nginxinc/nginx-unprivileged:stable-alpine AS final
COPY --from=build /app/dist /usr/share/nginx/html
COPY frontend/nginx/default.conf.template /etc/nginx/templates/default.conf.template
ENV API_ORIGIN=http://api:8080
EXPOSE 8080
