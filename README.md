# Movie Ticket Booking — Microservices + Angular

A local movie ticket booking system made of two independent .NET Web API microservices and an Angular SPA:

- **ShowService** — movies, shows and seats. Owns `ShowDb`.
- **BookingService** — bookings, booking status and dummy payment. Owns `BookingDb`.
- **frontend** — Angular app with show list, seat selection and booking result screens.

Each service has its own database and migrations. They never touch each other's database — BookingService calls ShowService over HTTP (`HttpClient`).

---

## Versions used

| Component | Version |
|---|---|
| .NET SDK | 10.0.401 (`net10.0`) |
| EF Core / SqlServer / Tools / Design | 10.0.16 |
| Swashbuckle.AspNetCore | 10.3.1 |
| dotnet-ef (local tool) | 10.0.16 |
| Angular CLI / Angular | 21.2.34 / 21.2.28 |
| Node.js | v20.20.2 (Angular 21 requires Node >= 20.19) |
| npm | 12.2.2 |
| Database | SQL Server 2025 LocalDB (`MSSQLLocalDB`) |
| OS tested on | Windows |

---

## Ports

| Service | URL |
|---|---|
| ShowService | http://localhost:5283 |
| BookingService | http://localhost:5243 |
| Angular frontend | http://localhost:4200 |
| Swagger (Show) | http://localhost:5283/swagger |
| Swagger (Booking) | http://localhost:5243/swagger |

---

## Database setup

Databases are created automatically on first run: ShowService runs `Database.MigrateAsync()` + seeding, BookingService runs `Database.MigrateAsync()` at startup. No manual SQL is required.

Connection strings (in each service's `appsettings.json`):

```
ShowDb:    Server=(localdb)\MSSQLLocalDB;Database=ShowDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
BookingDb: Server=(localdb)\MSSQLLocalDB;Database=BookingDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

Prerequisite: SQL Server Express LocalDB installed (comes with Visual Studio / SQL Server Express). Check with `sqllocaldb info`.

### Migrations

Both services have **two** migrations, applied in order by `database update` (or automatically at startup):

**ShowService**
1. `InitialCreate` — Movies, Shows, ShowSeats tables, FK relationships, unique index `(ShowId, SeatNumber)`, index on `(Status, HoldExpiresAt)`, seed data (3 movies, 6 shows, 48 seats each).
2. `AddSeatCategories` — adds `ShowSeats.Category` (int, default `0` = Regular, no data loss), then updates existing rows in rows E/F to Premium and price 350 via SQL. Rows A–D stay Regular at 200.

**BookingService**
1. `InitialCreate` — Bookings, BookingSeats tables, FK, unique filtered index `UX_BookingSeats_ActiveShowSeat (ShowId, ShowSeatId) WHERE IsActive = 1`, unique filtered index `UX_Bookings_UserId_IdempotencyKey (UserId, IdempotencyKey) WHERE IdempotencyKey IS NOT NULL`, `RowVersion` concurrency token, indexes on `(Status, HoldExpiresAt)` and `(Status, UpdatedAt)`.
2. `AddSeatCategorySnapshot` — adds `BookingSeats.Category` (int, default `0` = Regular) so each booking keeps its own category/price snapshot.

Run migrations manually from the repo root (local tool manifest is in `dotnet-tools.json`):

```bash
dotnet tool restore

# Apply
dotnet ef database update --project ShowService --startup-project ShowService
dotnet ef database update --project BookingService --startup-project BookingService

# Add a new migration
dotnet ef migrations add <Name> --project ShowService --startup-project ShowService --output-dir Migrations
dotnet ef migrations add <Name> --project BookingService --startup-project BookingService --output-dir Migrations
```

---

## Running the project

Open three terminals from the repo root:

```bash
# 1. ShowService (http://localhost:5283)
dotnet run --project ShowService --launch-profile http

# 2. BookingService (http://localhost:5243)
dotnet run --project BookingService --launch-profile http

# 3. Frontend (http://localhost:4200)
cd frontend
npm install
npm start
```

Then open **http://localhost:4200**.

> Note: the seeded fixed-date shows are in February 2027. If they have already passed when you run the app, ShowService's `DbInitializer` creates rolling shows (tomorrow + day after) so the list is never empty.

---

## Frontend

Angular 21 standalone components, signals, zoneless change detection, `@if`/`@for` control flow, lazy-loaded routes.

| Route | Screen | What it does |
|---|---|---|
| `/shows` | Show list | Upcoming shows, availability, from-price, booking-closed / sold-out badges |
| `/shows/:showId/seats` | Seat selection | 6×8 seat map (rows A–D Regular ₹200, rows E–F Premium ₹350), pick up to 6 seats, live total, hold & continue; refreshes seat status every 12 s |
| `/bookings/:bookingId` | Booking result | Status card, live 5-minute hold countdown, Pay / Simulate payment failure, auto-polls while confirming, ticket details |

- No login. On first load the app creates a guest ID (`guest-xxxxxxxx`) stored in `localStorage` and sends it as `X-User-Id` on every booking request.
- Each hold attempt sends a `Idempotency-Key` header (kept if the user retries the same selection, regenerated after a conflict or selection change).
- API base URLs are in `frontend/src/app/core/api.config.ts` (5283 / 5243).

---

## API reference

### ShowService (`http://localhost:5283`)

| Method | Route | Description |
|---|---|---|
| GET | `/api/shows` | Upcoming shows with `availableSeats`, `fromPrice`, `isBookable`, `bookingClosesAt` |
| GET | `/api/shows/{id}` | Show detail with seats and effective status (`Available`/`Held`/`Booked`) |
| POST | `/api/shows/{showId}/seats/hold` | Atomically hold 1–6 seats for a hold token (5 min) |
| POST | `/api/shows/{showId}/seats/release` | Release held seats for a token (idempotent) |
| POST | `/api/shows/{showId}/seats/confirm` | Mark held seats as booked (idempotent, expiry-checked) |

### BookingService (`http://localhost:5243`)

All endpoints require the `X-User-Id` header (except Swagger).

| Method | Route | Description |
|---|---|---|
| POST | `/api/bookings` | Create booking + hold seats. Optional `Idempotency-Key` header. `201` new, `200` duplicate key replay |
| GET | `/api/bookings/{id}` | Booking by ID |
| GET | `/api/bookings` | Current user's bookings (latest 50) |
| POST | `/api/bookings/{id}/pay` | Body `{ "simulateResult": "Success" \| "Failure" }` (defaults to Success) |

Errors are RFC 7807 `application/problem+json` with a machine-readable `code` (`ValidationFailed`, `SeatsUnavailable`, `BookingClosed`, `HoldExpired`, `BookingExpired`, `BookingCancelled`, `NotFound`, `ShowServiceUnavailable`, `ShowServiceTimeout`, …).

---

## Booking flow

1. Frontend `POST /api/bookings` with show, seat IDs, `X-User-Id`, `Idempotency-Key`.
2. BookingService fetches the show from ShowService, checks the 15-minute cutoff, asks ShowService to hold the seats, then stores a `PendingPayment` booking with seat price/category snapshots (`HoldExpiresAt = now + 5 min`).
3. User clicks Pay → `POST /api/bookings/{id}/pay`.
   - **Success**: booking moves `PendingPayment → Processing → PaymentReceived`, ShowService marks seats `Booked`, booking becomes `Confirmed` with a payment reference.
   - **Failure**: booking becomes `Cancelled`, seat rows deactivated, ShowService releases seats (available again immediately).
4. If the user does not pay in 5 minutes, the hold expires: ShowService's cleanup worker releases the seats, and BookingService's worker marks the booking `Expired`. Any late payment returns `409 BookingExpired`.
5. Booking closes 15 minutes before show start (`BookingClosed`).

Booking statuses: `PendingPayment`, `Processing`, `PaymentReceived`, `Confirmed`, `Cancelled`, `Expired`, `RefundPending`.

---

## Rush-hour handling & concurrency

**Requirement:** two users must not get the same seat, even simultaneously and across multiple service instances.

### What is used, and why

- **Database concurrency control (used here)** — ShowService holds/releases/confirms seats with a single conditional `UPDATE` (`ExecuteUpdateAsync`) inside a transaction:

  ```sql
  UPDATE ShowSeats SET Status = Held, HoldToken = @t, HoldExpiresAt = @e
  WHERE Id = @id AND ShowId = @show
    AND (Status = Available OR (Status = Held AND HoldExpiresAt <= @now)
         OR (Status = Held AND HoldToken = @t AND HoldExpiresAt > @now))
  ```

  If 0 rows are affected the seat is taken, the transaction rolls back and `409 SeatsUnavailable` is returned. Seat IDs are processed in sorted order to avoid deadlocks. Because the check and the write are one atomic statement enforced by the database (row locks + `READ COMMITTED`), it is correct with **any number of service instances** and survives crashes. The same pattern is used to claim a payment (`UPDATE Bookings SET Status = Processing WHERE Status = PendingPayment AND HoldExpiresAt > now`), so double-clicking Pay cannot charge/confirm twice.

  BookingService adds two DB-level guards as a second line of defence:
  - filtered unique index `UX_BookingSeats_ActiveShowSeat (ShowId, ShowSeatId) WHERE IsActive = 1` — two active bookings can never reference the same seat;
  - filtered unique index `UX_Bookings_UserId_IdempotencyKey` — idempotent duplicate requests return the original booking instead of creating a second one.

- **`lock` (C# `Monitor`) — not used.** Only works inside one process and only protects in-memory state. With multiple instances, a lock in instance A does nothing for instance B. Useful for tiny in-process shared state (e.g. a cache), not for cross-service data correctness.

- **`SemaphoreSlim` — not used.** Same single-process limitation as `lock`, but async-friendly (can be awaited). A static `SemaphoreSlim(1,1)` around the hold logic would serialize requests on one instance — it would pass a single-instance demo, but it does not give correctness across multiple instances, it does not protect writes coming from other code paths, and it doesn't survive a restart/crash. It is best for throttling concurrency inside one process (e.g. limiting parallel calls to a rate-limited API), not for enforcing seat uniqueness.

**Rule of thumb:** for correctness of shared persisted data → database concurrency control (atomic conditional updates, unique constraints, row versions/transactions). For limiting in-process parallelism or serializing in-memory work → `SemaphoreSlim`; for short synchronous in-memory critical sections → `lock`.

### Background processes

- ShowService `ExpiredHoldCleanupService` (every 15 s): releases `Held` seats whose `HoldExpiresAt <= now`. (Reads also treat expired holds as available immediately, so correctness does not depend on the worker timing.)
- BookingService `BookingLifecycleWorker` (every 10 s):
  - expires overdue `PendingPayment` bookings and deactivates their seat rows;
  - retries confirmation for `PaymentReceived` bookings (recovery);
  - cancels `Processing` bookings stuck for more than 2 minutes.

---

## Part B (optional) features

- **Idempotent booking request** — `Idempotency-Key` header + unique filtered index `(UserId, IdempotencyKey)`. Repeating the same request returns `200` with the same booking (also handled when the duplicate arrives concurrently after a hold conflict). The frontend keeps the same key across retries of the same selection.
- **Retry & timeout between services** — typed `ShowServiceClient` with 5 s per-attempt timeout and up to 3 attempts with exponential backoff for transient failures (`HttpRequestException`, timeout, 5xx/408/429). Business errors (4xx like `SeatsUnavailable`, `HoldExpired`) are **not** retried. Hold/release/confirm are naturally idempotent (keyed by hold token).
- **Recovery when payment succeeded but seat confirmation failed** — after a successful payment the booking is saved as `PaymentReceived` *before* calling ShowService confirm. If confirm fails with a transient error, `LastError`/`ConfirmAttempts` are recorded and `BookingLifecycleWorker` retries confirm in the background until it succeeds (`Confirmed`). If ShowService confirms the seats were lost (e.g. hold expired during an outage), BookingService first tries to re-hold with the same token and confirm; if that is impossible the booking is moved to `RefundPending` instead of being lost. Verified by stopping ShowService, paying (booking → `PaymentReceived`), then restarting ShowService (worker → `Confirmed`).

---

## Design decisions & assumptions

- **Price snapshot** — BookingService stores `UnitPrice` and `Category` per seat at hold time. Changing seat prices later in ShowService does not change existing bookings.
- **Server-side totals** — the frontend total is only a preview; BookingService computes the booking total from ShowService's hold response.
- **Hold token = booking ID** — the `Guid` booking ID is generated before calling ShowService and reused as the hold token, so booking and hold are linked without a second round trip.
- **Seats layout** — 6 rows × 8 seats (`A`–`D` Regular ₹200, `E`–`F` Premium ₹350), max 6 seats per booking, all constants in `ShowService/Domain/SeatLayout.cs`.
- **Time** — everything is stored in UTC; the frontend formats in the browser's local timezone. Hold length (5 min), booking cutoff (15 min), HTTP timeout/retries and worker intervals are configurable in `appsettings.json` (`Show` and `Booking` sections).
- **Dummy payment** — `SimulatedPaymentGateway`: `"Success"` produces a `PAY-yyyyMMddHHmmss-xxxxxxxx` reference; `"Failure"` declines and releases seats. No money moves.
- **Auth** — none; user identity is the `X-User-Id` header. Ownership of a booking is checked on pay (`403` for another user).
- **Routing & CORS** — CORS allows any origin/header/method for local development; Angular dev server is on 4200, APIs on 5283/5243.
- **Validation** — 1–6 distinct seats, seat must belong to the show, show must exist and be bookable; model-state errors and exceptions are returned as ProblemDetails with a `code`.
- **Logging** — structured `ILogger` logs for booking transitions, retries, expiry, cleanup and errors; EF Core SQL logging is set to `Warning`.
- **`ReclaimStaleBookingsAsync`** — when a new hold succeeds on seats that a stale `PendingPayment` booking still references (its hold expired but the worker has not processed it yet), the old active `BookingSeat` rows are deactivated so the unique filtered index does not block the new booking.

---

## Incomplete / limitations

- **`RefundPending`** is a terminal state in this local project — there is no real payment provider, so refunds are not processed automatically; it only records that money was captured but seats could not be confirmed.
- **Same-token re-hold during recovery** only succeeds if the seats are still free; otherwise the booking ends in `RefundPending` (see above).
- **Seat map refresh** in the UI is polling (12 s on seat selection, ~3 s on the booking result while confirming) — no SignalR/WebSocket push.
- **Single payment attempt semantics** — a booking can be paid once; after `Confirmed` repeated pay calls are idempotent and return the same booking. There is no cancel-booking endpoint for a confirmed booking.
- **No automated test project** — the backend flows were verified end-to-end against the running services (including 20 parallel requests for the same seat returning 1×201 and 19×409), and the Angular app was verified manually in a browser.

---

## Project layout

```
MovieTicketBooking/
├── ShowService/              # shows, seats, holds (port 5283, ShowDb)
│   ├── Contracts/            # DTOs
│   ├── Controllers/          # ShowsController
│   ├── Data/                 # ShowDbContext, SeedData, DbInitializer
│   ├── Domain/               # SeatLayout, ShowOptions
│   ├── Entities/             # Movie, Show, ShowSeat
│   ├── Services/             # SeatHoldService (atomic hold/release/confirm)
│   ├── BackgroundServices/   # ExpiredHoldCleanupService
│   └── Migrations/
├── BookingService/           # bookings, payment, recovery (port 5243, BookingDb)
│   ├── Controllers/          # BookingsController
│   ├── Data/                 # BookingDbContext
│   ├── Entities/             # Booking, BookingSeat
│   ├── Integrations/         # ShowServiceClient (typed HttpClient + retry)
│   ├── Services/             # BookingManager, PaymentGateway, BookingOptions
│   ├── BackgroundServices/   # BookingLifecycleWorker
│   └── Migrations/
├── frontend/                 # Angular 21 app (port 4200)
├── dotnet-tools.json         # local dotnet-ef tool manifest
└── README.md
```
