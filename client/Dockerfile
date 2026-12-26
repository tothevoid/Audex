FROM node:26.15.1-alpine AS builder

WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

#env
ARG SERVER_API_URL

ENV VITE_SERVER_API_URL=$SERVER_API_URL

COPY . .
RUN npm run build

FROM nginx:1.31.11-alpine

COPY --from=builder /app/nginx/conf.template /etc/nginx/templates/default.conf.template
COPY --from=builder /app/dist /usr/share/nginx/html

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
