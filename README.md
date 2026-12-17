# Fast Chat

React and TypeScript client for a real-time messaging service. [API calls](src/services) handle requests, [SignalR code](src/signalR) handles live events and [Vite](vite.config.ts) configures HTTPS and the PWA manifest.

## Local setup

1. Install Node.js 22.12 or newer. This repository contains the client. Run a compatible API and SignalR backend separately.
2. Check [the API base address](src/connection.tsx) and the hub configuration. The local API defaults to `https://localhost:7223/`.
3. Generate a fresh development certificate for localhost. Vite reads `localhost+2.pem` and `localhost+2-key.pem` from the repository root. Do not use the committed private key or commit your replacement.

```sh
npm ci
npm run dev
```

Open [Fast Chat](https://localhost:5173). With two test accounts, send a message in one browser session and verify that the other receives it without a refresh. If login works but messages stall, check the SignalR connection separately.

## Checks

Run `npm run lint` for ESLint and `npm run build` for TypeScript and Vite. The postbuild step copies the entry page to `dist/404.html` for static hosting.
