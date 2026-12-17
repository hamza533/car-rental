# Car Rental

Business logic, API and web front end for registering car rentals and calculating rental prices.

- **Backend:** ASP.NET Core (.NET 10), EF Core, PostgreSQL
- **Frontend:** Next.js 16 (App Router, React 19, TypeScript, Tailwind CSS)
- **Tests:** xUnit — unit tests for the business rules, integration tests against a real PostgreSQL database

## Contents

1. [Quick start](#quick-start)
2. [What the solution does](#what-the-solution-does)
3. [Assumptions](#assumptions)
4. [Design](#design)
5. [Authentication](#authentication)
6. [API](#api)
7. [Tests](#tests)
8. [Running the parts separately](#running-the-parts-separately)
9. [Project structure](#project-structure)
10. [Possible next steps](#possible-next-steps)

## Quick start

Requires Docker.

```bash
docker compose up --build
```

| What | Where |
|---|---|
| Web app | http://localhost:3000 |
| API reference (Scalar / OpenAPI) | http://localhost:5080/scalar |
| PostgreSQL | `localhost:5432`, database/user/password `car_rental` |

The database schema is created automatically on start-up (EF Core migrations).
If a port is already in use, override it: `WEB_PORT=3300 API_PORT=5081 DB_PORT=55432 docker compose up --build`.

**Sign in** with the development administrator `admin@carrental.local` / `Admin123!` (created on first start-up). Create clerk accounts under **Users**. Change or remove the seed account before using the system for real (see [Authentication](#authentication)).

## What the solution does

### Use case 1 — Registration of car delivery

When a car is handed out, the clerk registers booking number, registration number, the customer's personal identity number, car category, date and time of delivery and the current odometer reading.

### Use case 2 — Registration of returned car

When the car comes back, the clerk registers booking number, date and time of return and the odometer reading. The system then calculates the rental price:

| Category | Formula |
|---|---|
| Small car | `baseDailyRate × days` |
| Combi | `baseDailyRate × days × 1.3 + baseKmPrice × km` |
| Truck | `baseDailyRate × days × 1.5 + baseKmPrice × km × 1.5` |

Worked example with `baseDailyRate = 500`, `baseKmPrice = 2.50`, 3 days and 200 km:

| Category | Calculation | Price |
|---|---|---|
| Small car | 500 × 3 | 1 500.00 |
| Combi | 500 × 3 × 1.3 + 2.50 × 200 | 2 450.00 |
| Truck | 500 × 3 × 1.5 + 2.50 × 200 × 1.5 | 3 000.00 |

The web app also has a dashboard (cars out now, recent returns, revenue for the last 30 days), a searchable and paged list of rentals, a live price preview while a return is being registered, a printable receipt per rental, and user administration.

## Assumptions

The specification leaves some points open. These are the interpretations I made:

1. **Number of days.** Every started 24-hour period counts as one day, with a minimum of one day. 3 hours → 1 day, exactly 24 hours → 1 day, 24 hours and 1 minute → 2 days. Elapsed time is used, so time zones and daylight-saving changes cannot change the price. (An alternative would be counting calendar days; the rule is isolated in `RentalPeriod.CountDays`, so it is a one-line change.)
2. **Number of km** is the return odometer reading minus the delivery reading. A return reading lower than the delivery reading is rejected (odometer replacement or roll-over is not handled).
3. **The rates are locked at delivery.** `baseDailyRate` and `baseKmPrice` come from configuration and can change at any time. A rental keeps the rates that were in force when the car was handed out, so a price change during the rental does not change what the customer agreed to. The rates are stored on the rental row.
4. **Money** is calculated with `decimal` and rounded to two decimals, midpoint away from zero (0.065 → 0.07). The specification does not name a currency, so amounts are shown without one.
5. **"Combi"** is the estate car category.
6. **Booking numbers** are created outside this system (by the booking process) and are unique for ever — a returned rental's booking number cannot be reused.
7. **A car can only be out on one rental at a time.** Delivering a car that has not been returned is rejected. Registration numbers are compared without spaces and case (`abc 123` = `ABC123`).
8. **Personal identity number** is stored as entered (up to 50 characters) and not format-validated, because the specification says "or equivalent" and the system is meant for several customers, possibly in different countries. A country-specific validator (for example the Swedish checksum) can be added per customer.
9. **Times** are sent as ISO 8601 with time-zone offset and stored in UTC. The web app shows them in the user's local time. A return time before the delivery time is rejected.
10. **A return is registered once.** Correcting a registered return is out of scope.
11. **Out of scope:** a car register and customer register (the car category is given at delivery, as in the specification), bookings/reservations, invoicing.

## Design

The specification says the system will be adapted for several customers with different wishes for **storage** and **user interface**. The solution is therefore built so the business rules do not depend on either:

```
 Next.js web app ──HTTP──▶ CarRental.Api ──▶ CarRental.Application ──▶ CarRental.Domain
                                  │                    ▲ (ports)
                                  ▼                    │
                       CarRental.Infrastructure ───────┘
                       (EF Core + PostgreSQL, configuration)
```

- **Domain** (`CarRental.Domain`) — the `Rental` entity, car categories, pricing formulas, the day-count rule and the business errors. No dependencies on frameworks or databases.
- **Application** (`CarRental.Application`) — the two use cases in `RentalService`, and the ports it needs: `IRentalRepository` (storage) and `IPriceParametersProvider` (where the rates come from). Unit-tested with an in-memory repository.
- **Infrastructure** (`CarRental.Infrastructure`) — PostgreSQL via EF Core, and rates read from configuration. Another customer could use a different database or a rate service by implementing the two ports.
- **API** (`CarRental.Api`) — thin HTTP layer: maps requests to use cases and business errors to HTTP status codes.
- **Web app** (`frontend`) — one possible UI. It only talks to the API, so a different customer could get a different UI (or integrate the API into their own systems) without touching the business logic.

### Decisions worth discussing

- **New car categories (Strategy pattern).** Each category's formula is a class implementing `IPricingFormula`; `PriceCalculator` picks the right one. Adding a category means adding an enum value and one formula class — the use cases, API and storage do not change. A unit test fails if a category is added without a formula, and a delivery is refused up front if the installation cannot price the category, rather than failing at return.
- **Rates locked at delivery** (see assumption 3). The price is still calculated at return, as the specification says, but with the rates from delivery.
- **Correct under concurrent use.** Two clerks may work at the same time. The database enforces the rules that matter, not only the application code:
  - booking number is the primary key;
  - a partial unique index (`registration_number WHERE returned_at IS NULL`) makes it impossible for one car to be on two active rentals;
  - PostgreSQL's `xmin` is used as an optimistic concurrency token, so two simultaneous returns of the same rental cannot both be priced;
  - check constraints guard odometer readings, times and rates.
  Lost races are translated into the same business errors (`409 Conflict`) as the normal checks. Integration tests fire simultaneous requests to prove it.
- **Errors** are returned as RFC 7807 problem details with a machine-readable `code` (e.g. `CarAlreadyRented`), so any UI can show its own messages.
- **Web app:** server components fetch data and Server Actions submit the forms, so the browser never calls the API directly (no CORS, API address configured at runtime). Times are entered in local time and sent to the API as UTC.

## Authentication

Only signed-in staff can use the system. The **API enforces it**, not only the web app: every endpoint except `/health` and `/api/auth/login` requires a valid bearer token, so the business rules stay protected whichever UI a customer chooses.

- **ASP.NET Core Identity** stores users and roles in PostgreSQL (`identity` schema, own migrations, kept apart from the rental data). A customer with its own identity provider can replace it without touching the rental code.
- **Roles:** `Clerk` registers deliveries and returns and sees rentals; `Admin` can also create accounts (`/api/users`).
- **Login:** `POST /api/auth/login` with e-mail and password returns a bearer token (valid `Auth:AccessTokenHours`, default 8 hours — one shift). Wrong e-mail and wrong password give the same answer, and five failed attempts lock the account for five minutes. Passwords need 8+ characters with upper and lower case, a digit and a symbol.
- **Token keys** are stored in the database, so a restart of the API does not sign everybody out.
- **Web app:** the token is kept in an `httpOnly`, `SameSite=Lax` cookie that browser JavaScript cannot read; the Next.js server sends it to the API. A proxy sends visitors without a session to `/login`, and an expired token ends the session. Set `COOKIE_SECURE=true` when the web app is served over HTTPS.
- **First administrator:** created at start-up from `Auth:SeedAdmin:Email` / `Auth:SeedAdmin:Password` when no user with that e-mail exists. Development settings (`appsettings.Development.json`, used by `docker compose`) create `admin@carrental.local` / `Admin123!`; production settings create no account until these are set (for example with `Auth__SeedAdmin__Email` and `Auth__SeedAdmin__Password`).
- In the API reference (Scalar), log in with `POST /api/auth/login` and paste the `accessToken` as the bearer token.

## API

| Method | Path | Description | Responses |
|---|---|---|---|
| `POST` | `/api/deliveries` | Registration of car delivery | 201, 400, 409 |
| `POST` | `/api/returns` | Registration of returned car — returns the rental with its price | 200, 400, 404, 409 |
| `GET` | `/api/rentals?status=all\|active\|returned` | List rentals, newest first | 200, 400 |
| `GET` | `/api/rentals/{bookingNumber}` | One rental | 200, 404 |
| `POST` | `/api/returns/quote` | Price preview for a return, with the same rules; nothing is saved | 200, 400, 404, 409 |
| `GET` | `/api/pricing` | Current rates and the formula per category | 200 |
| `POST` | `/api/auth/login` | Sign in; returns a bearer token (anonymous) | 200, 401 |
| `GET` | `/api/auth/me` | The signed-in user and roles | 200 |
| `GET` | `/api/users` | List accounts (Admin) | 200, 403 |
| `POST` | `/api/users` | Create an account with role `Clerk` or `Admin` (Admin) | 201, 400, 403, 409 |

All endpoints except login and `/health` answer `401` without a valid `Authorization: Bearer <token>` header.

Example:

```http
POST /api/deliveries
Content-Type: application/json

{
  "bookingNumber": "B-1001",
  "registrationNumber": "ABC123",
  "customerId": "19850312-1234",
  "carCategory": "Combi",
  "deliveredAt": "2026-03-01T09:00:00Z",
  "odometerKm": 12000
}
```

```http
POST /api/returns
Content-Type: application/json

{
  "bookingNumber": "B-1001",
  "returnedAt": "2026-03-04T08:30:00Z",
  "odometerKm": 12200
}
```

Response (abridged): `{ "bookingNumber": "B-1001", "rentalDays": 3, "drivenKm": 200, "price": 2450.00, "status": "Returned", ... }`

Rates are configured in `backend/src/CarRental.Api/appsettings.json` (`Pricing:BaseDailyRate`, `Pricing:BaseKmPrice`) or with the environment variables `Pricing__BaseDailyRate` / `Pricing__BaseKmPrice`. Changes to `appsettings.json` apply to new deliveries without a restart.

## Tests

```bash
cd backend
dotnet test
```

The integration tests start a temporary PostgreSQL container with Testcontainers, so Docker must be running.

**Unit tests** (`tests/CarRental.UnitTests`, 86 tests)
- every formula with known values, both parameters varying, zero rates, rounding, decimal precision;
- day counting at the boundaries (0 min, 24 h, 24 h + 1 s, time zones);
- delivery validation (required fields, lengths, negative odometer, unknown category, UTC normalisation);
- return rules (time before delivery, lower odometer, double return, rates locked at delivery);
- the use cases end to end with an in-memory repository (duplicate booking, car already out, car can be rented again after return, rate change during a rental, filters);
- the price preview gives the same price as the return, applies the same rules and saves nothing.

**Integration tests** (`tests/CarRental.IntegrationTests`, 40 tests) — the real API over HTTP against PostgreSQL:
- delivery → return → price for each category, and what is stored in the database;
- status codes and error codes for every rule;
- five simultaneous deliveries of the same car → exactly one succeeds;
- five simultaneous returns of the same rental → priced exactly once;
- every endpoint refuses anonymous calls and invalid tokens; login, wrong credentials, lock-out after five failures;
- a clerk cannot manage users; an admin can create a user who can then sign in; invalid accounts are rejected.

Frontend checks: `cd frontend && npm run lint && npm run build`.

## Running the parts separately

**Database only:** `docker compose up db`

**API** (needs the .NET 10 SDK):

```bash
cd backend
dotnet run --project src/CarRental.Api
```

Listens on http://localhost:5080. The connection string is in `appsettings.json` (`ConnectionStrings:CarRental`).

**Web app** (needs Node.js 22):

```bash
cd frontend
npm install
npm run dev
```

Opens on http://localhost:3000 and calls the API at `API_URL` (default `http://localhost:5080`).

**New database migration:** `dotnet tool restore`, then
`dotnet ef migrations add <Name> --context CarRentalDbContext --project src/CarRental.Infrastructure --startup-project src/CarRental.Infrastructure --output-dir Persistence/Migrations`
(identity tables: `--context AuthDbContext --output-dir Identity/Migrations`)

## Project structure

```
car-rental/
├── docker-compose.yml
├── backend/
│   ├── CarRental.slnx
│   ├── src/
│   │   ├── CarRental.Domain/          Rental, CarCategory, pricing formulas, RentalPeriod, errors
│   │   ├── CarRental.Application/     RentalService (use cases), ports, DTOs
│   │   ├── CarRental.Infrastructure/  EF Core DbContexts, repository, migrations, rate provider, Identity store
│   │   └── CarRental.Api/             Endpoints, authentication setup, error mapping, Program.cs
│   └── tests/
│       ├── CarRental.UnitTests/
│       └── CarRental.IntegrationTests/
└── frontend/
    └── src/
        ├── app/
        │   ├── login/                 Sign-in page
        │   └── (app)/                 Signed-in pages: dashboard, delivery, return, rental details, users
        ├── components/                Layout, badges, alerts, stat tiles, form parts
        ├── lib/                       API client, session cookie, types, formatting
        └── proxy.ts                   Redirects visitors without a session to /login
```

## Possible next steps

- Single sign-on with a customer's identity provider (OpenID Connect), password reset by e-mail, and deactivating accounts.
- Record which user registered each delivery and return.
- Rates stored in the database with an effective date and an admin page, instead of configuration.
- Car register, so the category and current odometer reading are looked up from the registration number.
- Corrections of a registered return, with an audit trail.
- Per-customer validation of the personal identity number.
