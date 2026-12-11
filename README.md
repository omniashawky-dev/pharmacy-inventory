# Pharmacy inventory API + Angular front end

A small but complete pharmacy stock application: track products and batches, dispense
stock with first-expiry-first-out (FEFO) rules, and surface low-stock and near-expiry
alerts.

> **Personal portfolio project.** This is a demo I built to practise and show my work in
> ASP.NET Core and Angular. It is not client work, it is not connected to any real
> pharmacy, and it contains no data from any employer or customer.

## Features

- **JWT authentication** with two roles: `Pharmacist` (day-to-day work) and `Manager`
  (also allowed to create and edit products).
- **Stock by batch** — each product has one or more batches, each with its own expiry date
  and quantity on hand.
- **Dispensing with FEFO** — a dispense request takes the batch that expires soonest first,
  ignores expired batches, and can span several batches. Insufficient stock returns
  `409 Conflict` with the quantity actually available.
- **Alerts** — products at or below their reorder level, and batches expiring in the next
  60 days.
- **Angular front end** — login, searchable stock table with inline dispense, and an alerts
  page. Lazy-loaded routes, a functional HTTP interceptor that adds the bearer token, and a
  route guard.

## Stack

| Layer | Technology |
| --- | --- |
| API | ASP.NET Core 8 Web API, C# |
| Data | EF Core 8 with SQLite |
| Auth | JWT bearer tokens, `PasswordHasher<T>` for stored passwords |
| Tests | xUnit (dispensing rules) |
| Front end | Angular 18 (standalone components, signals, reactive forms) |
| Docs | Swagger / OpenAPI |

## Layout

```
backend/
  src/Pharmacy.Api/        Web API: controllers, EF Core context, services, seed data
  tests/Pharmacy.Tests/    xUnit tests for the dispensing rules
frontend/                  Angular application
```

## Running it

### 1. API

```bash
cd backend/src/Pharmacy.Api
dotnet restore
dotnet run --urls http://localhost:5080
```

The SQLite database (`pharmacy.db`) is created and seeded on first run.
Swagger UI: <http://localhost:5080/swagger>

Demo users (seeded, demo only):

| Username | Password | Role |
| --- | --- | --- |
| `pharmacist` | `pharmacist123` | Pharmacist |
| `manager` | `manager123` | Manager |

### 2. Front end

```bash
cd frontend
npm install
npm start
```

The app runs at <http://localhost:4200> and calls the API at `http://localhost:5080`
(see `src/app/core/config.ts`). CORS is open in the API for local development.

### 3. Tests

```bash
cd backend
dotnet test tests/Pharmacy.Tests/Pharmacy.Tests.csproj
```

## API

| Method | Route | Notes |
| --- | --- | --- |
| `POST` | `/api/auth/login` | Returns a JWT, name and role |
| `GET` | `/api/products?search=` | Stock on hand and nearest expiry per product |
| `GET` | `/api/products/{id}` | Product with its batches |
| `POST` | `/api/products` | Manager only |
| `PUT` | `/api/products/{id}` | Manager only |
| `GET` | `/api/batches?productId=` | Batches ordered by expiry |
| `POST` | `/api/batches` | Book stock in (new batch, or add to an existing batch number) |
| `POST` | `/api/dispense` | FEFO dispensing |
| `GET` | `/api/alerts` | Low stock + expiring within 60 days |

Example:

```bash
curl -X POST http://localhost:5080/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"username":"pharmacist","password":"pharmacist123"}'
```

## Design notes

- **Why FEFO in a service, not a controller?** The rule ("use what expires first, never
  dispense expired stock, split when one batch is short") is the core of the domain, so it
  lives in `DispenseService` and is covered by unit tests against an in-memory SQLite
  database.
- **Why batches instead of a single stock number?** Real pharmacy stock is batch- and
  expiry-aware; a single counter cannot answer "what expires next month".
- **Money as `decimal`** in the domain model, stored as a double by SQLite (fine for a demo;
  a production system would use a decimal column or integer minor units).

## License

MIT — see [LICENSE](LICENSE).
