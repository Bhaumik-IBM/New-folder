# BookStore API Reference

Base URL (local): `http://127.0.0.1:5080`
Interactive docs (Development only): `/swagger` · Raw OpenAPI 3.1 document: `/openapi/v1.json`

![Swagger UI](images/swagger-ui.png)

## Endpoint summary

| # | Method | Path | Auth | Description |
|---|--------|------|------|-------------|
| 1 | POST | `/api/auth/register` | Public | Create a customer account |
| 2 | POST | `/api/auth/login` | Public | Exchange credentials for a JWT |
| 3 | GET | `/api/books` | Public | Search, filter, sort and page the catalogue |
| 4 | GET | `/api/books/{id}` | Public | Get one book |
| 5 | POST | `/api/books` | **Admin** | Add a book to the catalogue |
| 6 | POST | `/api/orders` | Customer/Admin | Place an order |
| 7 | GET | `/api/orders` | Customer/Admin | List my orders (newest first) |
| 8 | GET | `/api/orders/{id}` | Customer/Admin | Get one of my orders |
| 9 | POST | `/api/orders/{id}/cancel` | Customer/Admin | Cancel one of my orders |

## Authentication

1. `POST /api/auth/register`, then `POST /api/auth/login`.
2. Send the returned token on protected calls: `Authorization: Bearer <accessToken>`.
3. In Swagger UI click **Authorize** and paste the token (without the `Bearer ` prefix).

Tokens are HS256-signed JWTs with claims `sub` (user id), `email` and `role` (`Customer` or `Admin`).
Lifetime is set by `Jwt:ExpiryMinutes` (default 60).

| Status | Meaning |
|--------|---------|
| 401 | Missing, invalid or expired token |
| 403 | Valid token, but the role is not allowed (for example a Customer calling `POST /api/books`) |

## Auth

### POST `/api/auth/register`
Request:
```json
{ "email": "reader@example.com", "password": "at-least-10-characters" }
```
Rules: valid email (max 256), password 10–128 characters. Emails are stored lower-cased.

| Status | Body |
|--------|------|
| 201 | `{ "id": "guid", "email": "reader@example.com", "role": "Customer" }` |
| 400 | Validation errors |
| 409 | Email already registered |

### POST `/api/auth/login`
Request: `{ "email": "...", "password": "..." }`

| Status | Body |
|--------|------|
| 200 | `{ "accessToken": "<jwt>", "expiresAt": "2026-12-18T10:00:00Z" }` |
| 401 | Invalid credentials (the same response for unknown email and wrong password) |

## Books

### GET `/api/books`
All query parameters are optional.

| Parameter | Type | Description |
|-----------|------|-------------|
| `search` | string | Case-insensitive match on title or author |
| `category` | string | Exact category, case-insensitive (for example `Self-help`) |
| `language` | string | Exact language, case-insensitive |
| `format` | enum | `Paperback`, `Hardcover` or `EBook` |
| `minPrice`, `maxPrice` | decimal | Inclusive price range |
| `sort` | string | `price_asc`, `price_desc`, `newest`; default is by title |
| `page` | int | 1-based, default 1 |
| `pageSize` | int | Default 20, capped at 50 |

Example: `GET /api/books?category=Self-help&format=Paperback&sort=price_desc&page=1&pageSize=10`

Response `200`:
```json
{
  "items": [
    {
      "id": "guid", "title": "The Art of Focus", "author": "Arjun Patel",
      "publisher": "ABC Publishers", "isbn": "9780000000011",
      "category": "Self-help", "language": "English",
      "format": "Paperback", "price": 399.00, "inStock": true
    }
  ],
  "page": 1, "pageSize": 10, "totalCount": 1
}
```
`inStock` is always `true` for eBooks.

### GET `/api/books/{id}`
`200` returns one book (same shape as an item above). `404` if the id does not exist.

### POST `/api/books` (Admin)
Request:
```json
{
  "title": "Joy of Minimalism", "author": "Daniel Reed", "publisher": "ABC Publishers",
  "isbn": "9780000000035", "category": "Self-help", "language": "English",
  "format": "Paperback", "price": 149.00, "stock": 80
}
```
Rules: price 0.01–100000, stock 0–1,000,000. Stock is forced to 0 for `EBook`.

| Status | Meaning |
|--------|---------|
| 201 | Created, with a `Location` header pointing at `GET /api/books/{id}` |
| 400 | Validation errors |
| 403 | Caller is not an Admin |
| 409 | ISBN already exists |

## Orders
All order endpoints require a token. The user comes from the token, never from the request body, so a user can only see and cancel their own orders. Another user's order returns `404`.

### POST `/api/orders`
Request:
```json
{
  "items": [ { "bookId": "guid", "quantity": 2 } ],
  "shippingAddress": {
    "fullName": "Test User", "line1": "1 Main St", "city": "Pune",
    "state": "MH", "pin": "411001", "country": "India"
  }
}
```
Behaviour:
- The total is computed on the server from current book prices. The unit price and title are snapshotted into the order.
- Lines for the same book are merged. Maximum 10 copies per book, and 1–50 lines per order.
- Stock is reduced for physical books. eBooks do not use stock.

| Status | Meaning |
|--------|---------|
| 201 | Order placed (response below) |
| 400 | Validation error, unknown book, insufficient stock, or more than 10 copies of a book |
| 401 | No or invalid token |

Response body (also returned by endpoints 7, 8 and 9):
```json
{
  "id": "guid", "status": "Placed", "total": 798.00, "createdAt": "2026-12-18T09:00:00Z",
  "shippingAddress": { "fullName": "Test User", "line1": "1 Main St", "city": "Pune", "state": "MH", "pin": "411001", "country": "India" },
  "lines": [
    { "bookId": "guid", "title": "The Art of Focus", "format": "Paperback",
      "unitPrice": 399.00, "quantity": 2, "lineTotal": 798.00 }
  ]
}
```

### GET `/api/orders`
`200` returns an array of the caller's orders, newest first.

### GET `/api/orders/{id}`
`200` returns the order. `404` if it does not exist or belongs to someone else.

### POST `/api/orders/{id}/cancel`
Cancels a `Placed` order and restores stock for physical books.

| Status | Meaning |
|--------|---------|
| 200 | Order returned with status `Cancelled` |
| 400 | Order is not in the `Placed` state (for example already cancelled) |
| 404 | Not found, or not the caller's order |

Order status lifecycle in this POC: `Placed` → `Cancelled`.

## Error format
Errors use RFC 7807 `application/problem+json`:
```json
{ "status": 409, "title": "Conflict", "detail": "A book with this ISBN already exists." }
```
Unexpected server errors return `500` with no detail. The cause is only written to the server log.

## Not implemented yet
The domain model in the design phase also covers cart, wishlist, reviews, coupons, payments, shipping and recommendations. None of those endpoints exist in this POC.
