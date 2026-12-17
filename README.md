# Fast Chat

React and TypeScript client for a real-time messaging service. [API calls](src/services) handle requests, [SignalR code](src/signalR) handles live events and [Vite](vite.config.ts) configures HTTPS and the PWA manifest.

## Local setup

1. Install Node.js 22.12 or newer. This repository contains the client. Run a compatible API and SignalR backend separately.
2. Check [the API base address](src/connection.tsx) and the hub configuration. The local API defaults to `https://localhost:7223/`.
3. For HTTPS, place a fresh localhost certificate and private key in `.certs/cert.pem` and `.certs/key.pem`. Both are ignored. Without the pair Vite uses local HTTP. Use the URL printed by Vite.

```sh
npm ci
npm run dev
```

Open the printed address. With two test accounts, send a message in one browser session and verify that the other receives it without a refresh. If login works but messages stall, check the SignalR connection separately.

The admin log view expects `api/Admin/GetLogs` relative to the configured API. Set `VITE_ADMIN_LOGS_PATH` to the matching relative path if your server uses another route.

## Checks

Run `npm run lint` for ESLint and `npm run build` for TypeScript and Vite. The postbuild step copies the entry page to `dist/404.html` for static hosting.
