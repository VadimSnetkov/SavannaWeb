FROM node:26-bookworm-slim AS build
WORKDIR /app
COPY Savanna.Web/package.json ./
RUN npm install --no-audit --no-fund
COPY Savanna.Web/ ./
RUN npm run build

FROM nginx:stable-alpine
COPY Savanna.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
