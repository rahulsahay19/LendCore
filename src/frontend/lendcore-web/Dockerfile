FROM node:24-alpine AS build
WORKDIR /app
COPY src/frontend/lendcore-web/package*.json ./
RUN npm ci
COPY src/frontend/lendcore-web/ ./
RUN npm run build

FROM nginx:1.29-alpine
COPY src/frontend/lendcore-web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/lendcore-web/browser /usr/share/nginx/html
EXPOSE 80
