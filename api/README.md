# Fast Chat API

[![Build](https://github.com/alikorogluts/Chat-App/actions/workflows/build.yml/badge.svg)](https://github.com/alikorogluts/Chat-App/actions/workflows/build.yml)

ASP.NET Core 10 backend for the [Fast Chat React client](../README.md), maintained in the same repository. HTTP endpoints persist conversations to SQL Server. SignalR delivers events to the recipient’s authenticated devices.

[Account endpoints](chatApi/Controllers/AccountController.cs) · [Messaging](chatApi/Controllers/MessageController.cs) · [Moderation](chatApi/Controllers/AdminController.cs) · [React integration](https://github.com/alikorogluts/Chat-App#integration-notes)

## Web client contract

| React feature | API entry point | Client behavior |
| --- | --- | --- |
| Sign in | `POST /api/Account/Login` | Axios sends the secure session cookie with subsequent requests |
| Conversations | `GET /api/Message/GetInbox` | Load the inbox before applying live updates |
| Live events | `/chatHub` | SignalR uses the same origin and cookie as the HTTP client |
| Moderation logs | `GET /api/Admin/GetAllLogs` | The admin dashboard accepts optional date filters |

## Build and regression tests

With the .NET 10 SDK installed, run these commands from the `api/` directory. The checks use an in-memory database and do not send email.

```sh
dotnet build chatApi.sln -c Release
dotnet run --project checks -c Release
```

The [checks](checks/Program.cs) cover unauthorized message changes, the hub authorization requirement and invalid attachment paths and mismatched file signatures.

## Local development

Run the commands from the `api/` directory.

Use SQL Server, the EF Core 10 CLI and a trusted ASP.NET Core development certificate. Set the following variables in the same shell. Keep the signing key stable between runs if existing sessions should remain valid.

```sh
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__ChatApiDb='<development SQL Server connection string>'
export JwtSettings__Key="$(openssl rand -hex 32)"
dotnet ef database update --project chatApi
dotnet run --project chatApi --urls https://localhost:7223
```

Open [Swagger UI](https://localhost:7223/swagger). For browser sessions, serve the React client over HTTPS on localhost port 5173. The login cookie uses HttpOnly, Secure and SameSite Strict. The default token lifetime is 60 minutes.

### Email configuration

Use a test mailbox. Set these environment variables before starting the API to enable registration, password resets and support notifications.

| Variable | Purpose |
| --- | --- |
| `Email__SenderEmail` and `Email__SenderName` | From address and display name |
| `Email__SmtpServer` and `Email__SmtpPort` | SMTP host and port, default 587 with STARTTLS or 465 with implicit TLS |
| `Email__SmtpPassword` | Mailbox credential supplied outside Git |
| `Email__Support` | Recipient for support requests |

## Request flow

1. Request a code via `POST /api/Account/SendCode`. Use type 0 for registration or 1 for a password reset. The code expires after two minutes.
2. Register via `POST /api/Account/Register`, then sign in via `POST /api/Account/Login`.
3. Connect to `/chatHub` and subscribe to `ReceiveMessage`, `ReceiveUpdatedMessage` and `ReceiveDeletedMessage`.
4. Submit multipart data to `POST /api/Message/SendMessageWithFile` with `receiverId` and text or a file. Refresh `GET /api/Message/GetInbox` after reconnecting.

Password resets use `PUT /api/Account/ResetPassword` with `email`, `code` and `newPassword` (10–128 characters). Older clients that send only a code must update their reset form.

## Boundaries

- Only senders may edit or delete messages. The [hub](chatApi/Hubs/ChatHub.cs) exposes no client-callable publishing methods.
- [Attachments](chatApi/Controllers/MessageController.cs) are stored outside the public web root. Message participants can retrieve their files. Admins can access complaint attachments. The upload limit is 10 MB per file; uploads must match a supported file signature. Downloads are non-cacheable, and non-image files are served as attachments.
- [Administration](chatApi/Controllers/AdminController.cs) requires the admin role. The initial schema does not provision an administrator.
- This is a development project. Before deployment, add malware scanning and deeper file content inspection, log retention controls and end-to-end tests against SQL Server and an SMTP sandbox. Keep logs, attachments and secrets outside version control.
