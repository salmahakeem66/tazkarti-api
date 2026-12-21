# Tazkarti API

ASP.NET Core Web API for event discovery, authentication, ticket bookings, and Admin management.

## Requirements

- .NET 10 SDK
- SQL Server (the current development configuration uses local SQL Server)
- The API's `TazkartiDb` connection string
- A JWT signing secret of at least 32 bytes

## Quick setup (Windows)

From this folder, double-click `setup.cmd` or run it in a terminal. It works even when PowerShell blocks scripts:

```powershell
.\setup.cmd
```

The script checks the .NET SDK, restores the EF Core tool, creates any missing user secrets (a random JWT key, a LocalDB connection string, and optionally an Admin email and password), starts LocalDB and applies the migrations. It never overwrites secrets that already exist. Options: `-AdminEmail you@example.com`, `-SkipDatabase`.

Then start the API:

```powershell
dotnet run --launch-profile http
```

## Deploying online

To host the API, database and website for free with a shareable link (Azure + Netlify), follow [DEPLOYMENT.md](DEPLOYMENT.md).

## Manual setup

From this project directory, keep secrets out of committed JSON files and use .NET User Secrets:

```powershell
dotnet user-secrets set "Jwt:SigningKey" "your-private-random-secret-at-least-32-bytes"
dotnet user-secrets set "ConnectionStrings:TazkartiDb" "your-local-SQL-Server-connection-string"
```

To provision the first Admin account, configure both values. The account is created/assigned the Admin role at API startup; there is no public Admin registration endpoint.

```powershell
dotnet user-secrets set "AdminBootstrap:Email" "admin@example.com"
dotnet user-secrets set "AdminBootstrap:Password" "your-private-strong-password"
```

Apply EF Core migrations, then run the HTTP profile on port `5051`:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef -- database update
dotnet run --launch-profile http
```

## API routes

- Public: `GET /api/events`, `GET /api/events/{eventId}`, `GET /api/events/{eventId}/seats`, `POST /api/auth/register`, `POST /api/auth/login`.
- Authenticated account: `GET /api/auth/me`.
- Client role: `GET /api/bookings?offset=0&limit=10`, `GET /api/bookings/{bookingId}`, `POST /api/bookings` (pays and reserves), `DELETE /api/bookings/{bookingId}` (cancels and refunds).
- Admin role: `GET /api/admin/summary`, `GET /api/admin/events`, `GET /api/admin/events/{eventId}`, `POST /api/admin/events`, `PUT /api/admin/events/{eventId}`, `PATCH /api/admin/events/{eventId}/deactivate`, `GET /api/admin/bookings`, `GET /api/admin/sales` (revenue, refunds and tickets per event and per payment method).

Request examples are in `Tazkarti.Api.http`. OpenAPI JSON is available at `/openapi/v1.json` in Development.

## Database and booking behavior

- The public catalog only lists active events that have not happened yet. Booking an event whose date has passed returns `409 Conflict`, and the Admin create/edit endpoints reject dates in the past (`400`).
- Event times are stored in UTC. The frontend shows them in the viewer's local time.
- In Development, `Data/DevelopmentSeeder.cs` adds sample events with seat maps on startup if they are missing: Cairo Music Night, Salma's Christmas Gathering, Farah's Dish Party, Your Next Workout Session | Coach Ziad, and Jana's Trip to Aswan.

EF Core migrations are under `Migrations/`. Creating an event creates its requested seat rows in the same transaction. A booking stores a ticket-price snapshot. Seat availability is updated with a conditional database write in a transaction; conflicting reservations return `409 Conflict`. Cancellation marks a booking `Cancelled` and releases its seats while preserving booking history.

## Demo payments (bonus feature)

`POST /api/bookings` now requires a `payment` object. `PaymentService` simulates a payment gateway: it validates card details (Luhn checksum, expiry, CVV) or an 11-digit mobile wallet number, then approves or declines. **No money is charged.** Full card numbers and CVVs are never stored; a `Payments` row keeps only the amount, method, status, last four card digits and a transaction reference (`TZK-yyyyMMdd-XXXXXXXX`). Payment is authorized before any seat is claimed, so a declined payment changes nothing. Cancelling a booking marks its payment `Refunded`.

| Test input | Result |
|---|---|
| Card `4242 4242 4242 4242`, any future expiry, any 3-digit CVV | Approved |
| Card `4000 0000 0000 0002` | Declined (`402 Payment Required`) |
| Wallet `01000000000` | Declined (`402 Payment Required`) |
| Any other `01…` 11-digit wallet number | Approved |

Payment statuses and methods are C# enums (`PaymentStatus`, `PaymentMethod`) stored as strings.

