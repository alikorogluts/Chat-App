# Fast Chat

[![Build](https://github.com/alikorogluts/Chat-App/actions/workflows/build.yml/badge.svg)](https://github.com/alikorogluts/Chat-App/actions/workflows/build.yml)

Full-stack real-time messaging application built with React, TypeScript, ASP.NET Core, SignalR and SQL Server. The browser client and server are maintained together in this public repository.

## Features

- Email verification, account registration, sign-in and password recovery.
- Live conversations with message editing, deletion and attachment sharing.
- Inbox refresh and connection recovery after a network interruption.
- Role-based moderation, complaints and activity logs.

## Technology stack

| Client | Server | Data and transport |
| --- | --- | --- |
| React, TypeScript, Vite | ASP.NET Core 10, EF Core | SQL Server, SignalR, HTTP/JSON |

| Explore | What happens |
| --- | --- |
| [Account requests](src/services) | Sign in with a secure cookie, verify email and reset a password |
| [Messenger](src/View/MessengerScreens) | Open the inbox, send attachments and edit or delete messages |
| [SignalR connection](src/signalR/chatSignalIR.tsx) | Receive new messages, edits and deletions across signed-in devices |
| [Admin panel](src/View/Admin) | Review users, complaints, backgrounds and activity |

## How a message arrives

```mermaid
sequenceDiagram
    participant A as Sender
    participant API as Fast Chat API
    participant DB as SQL Server
    participant B as Recipient
    B->>API: Connect to /chatHub with session cookie
    A->>API: POST /api/Message/SendMessageWithFile
    API->>DB: Save message
    API-->>B: ReceiveMessage
    API-->>A: Saved message
```

## Run locally

1. Follow the [API setup instructions](api/README.md) and start Fast Chat API at `https://localhost:7223`. The [Axios client](src/connection.tsx) and SignalR share the same origin.
2. Use Node.js 22.12 or newer. For cookie-based login, place a trusted localhost certificate in `.certs/cert.pem` and its matching private key in `.certs/key.pem`. Keep both local. Vite falls back to HTTP without them, which is suitable for UI work only.
3. Run the following commands and open `https://localhost:5173`. If Vite selects another port, align the backend CORS origin.

```sh
npm ci
npm run dev
```

To check live delivery, sign in with two test accounts in separate browser profiles. Send a message, edit it, then delete it. Each change should appear in the other profile without reloading. The client keeps one SignalR connection per signed-in user, retries interrupted connections and reloads the inbox and open conversation after reconnecting. The archived video-call component is a UI prototype, not WebRTC calling support.

## Integration notes

- Password resets submit the email, verification code and a new password of 10–128 characters. The server never needs to send the password by email.
- The log viewer requests `api/Admin/GetAllLogs`. Use `VITE_ADMIN_LOGS_PATH` only for a different relative path. Browser environment variables are public.
- Run `npm run lint` for ESLint and `npm run build` for TypeScript and Vite. The postbuild step copies the entry page to `dist/404.html` for static hosting.

## Repository structure

| Directory | Purpose |
| --- | --- |
| [src/](src/) | React screens, API requests and SignalR client |
| [api/chatApi/](api/chatApi/) | ASP.NET Core controllers, services, models and migrations |
| [api/checks/](api/checks/) | Backend regression checks |
| [.github/workflows/](.github/workflows/) | Automated frontend and backend builds |

## Verification

Run the checks from the repository root:

```sh
npm ci
npm run build
dotnet build api/chatApi.sln -c Release
dotnet run --project api/checks -c Release
```

These checks validate compilation and selected backend rules, not a live database, SMTP mailbox or two-browser session. Before deployment, review the [server security and operational boundaries](api/README.md#boundaries).

The API and web client build in the same GitHub Actions workflow. The API is published as a clean source snapshot, rather than importing the private repository history.
