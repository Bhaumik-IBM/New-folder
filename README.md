# BookStore API (POC)

.NET 10 · EF Core · PostgreSQL · JWT · OpenAPI/Swagger UI · xUnit

Implemented: **Auth** (register/login → JWT), **Catalog** (search/filter/sort/page, get, admin create), **Orders** (place, list, get, cancel).

> **Built with IBM Bob.** The requirements, DDD model, code, tests, run-time fixes and documentation in this repository were produced by IBM Bob working as an agent in the IDE. See **[docs/BOB_USAGE.md](docs/BOB_USAGE.md)** for the workflow, the prompts used, what Bob did on its own, and the problems it found and fixed by running the code.

## Run

Prerequisites: .NET 10 SDK and a running PostgreSQL server. The database does not need to exist; it is created on first start.

```powershell
cd src/BookStore.Api

# Required secrets (stored outside the repo by the .NET user-secrets tool)
dotnet user-secrets set "Jwt:Key" "<random string, 32+ chars>"
dotnet user-secrets set "ConnectionStrings:Default" "Host=127.0.0.1;Port=5432;Database=bookstore;Username=<db user>;Password=<db password>"

# Optional: creates an Admin user on startup (needed for POST /api/books)
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com"
dotnet user-secrets set "Seed:AdminPassword" "<admin password>"

dotnet run   # uses Properties/launchSettings.json -> Development: creates the schema and seeds sample books
```

Never commit passwords or keys. `appsettings.json` deliberately contains none.

Swagger UI: http://127.0.0.1:5080/swagger  (use **Authorize** with the token from `POST /api/auth/login`).

![Swagger UI](docs/images/swagger-ui.png)

Full endpoint documentation with request/response examples: **[docs/API.md](docs/API.md)**

| Method | Path | Auth |
|--------|------|------|
| POST | `/api/auth/register` | Public |
| POST | `/api/auth/login` | Public |
| GET | `/api/books` | Public |
| GET | `/api/books/{id}` | Public |
| POST | `/api/books` | Admin |
| POST | `/api/orders` | Bearer |
| GET | `/api/orders` | Bearer |
| GET | `/api/orders/{id}` | Bearer |
| POST | `/api/orders/{id}/cancel` | Bearer |

## Test

```powershell
dotnet test
```

Tests are unit tests over the services using the EF Core InMemory provider (no database needed). Latest run: **22 passed, 0 failed**.

![Unit test run](docs/images/unit-tests.png)

Test list and coverage notes: **[docs/TESTING.md](docs/TESTING.md)**

## Documentation

| Document | Contents |
|----------|----------|
| [docs/BOB_USAGE.md](docs/BOB_USAGE.md) | How IBM Bob was used to build this project |
| [docs/API.md](docs/API.md) | Endpoint reference with examples |
| [docs/TESTING.md](docs/TESTING.md) | Unit tests and the latest run |
| [docs/BookStore-Project-Summary.docx](docs/BookStore-Project-Summary.docx) | Word summary of the whole project |
