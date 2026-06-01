FROM node:22-alpine
WORKDIR /app
COPY package*.json package-lock.json ./
RUN npm ci --no-audit
COPY . .
EXPOSE 3000
CMD ["npm", "start", "--", "--host", "0.0.0.0", "--no-open"]
