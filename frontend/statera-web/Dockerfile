FROM node:20 AS build
WORKDIR /app
COPY . .
ARG VITE_API_BASE_URL=""
RUN npm ci && VITE_API_BASE_URL="$VITE_API_BASE_URL" npm run build
FROM nginx:1.27-alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 8080
