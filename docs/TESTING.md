# Unit Tests

Framework: xUnit 2.9 on .NET 10. Run from the repository root:

```powershell
dotnet test BookStore.slnx
# per-test output:
dotnet test BookStore.slnx --logger "console;verbosity=detailed"
```

The tests exercise the service layer (`AuthService`, `BookService`, `OrderService`) against the EF Core **InMemory** provider, so no PostgreSQL instance is needed. Each test gets its own isolated database.

## Latest run

![Unit test run](images/unit-tests.png)

The image is a rendering of the real `dotnet test` console output (not a live terminal capture). Result: **22 passed, 0 failed, 0 skipped**.

## What is covered

### Auth (`AuthServiceTests`, 6 tests)
| Test | Verifies |
|------|----------|
| `Register_StoresHashedPassword_AndNormalizesEmail` | Password is stored as a PBKDF2 hash, never in clear text. Email is lower-cased. New users get the `Customer` role. |
| `Register_DuplicateEmail_ThrowsConflict_EvenWithDifferentCase` | Duplicate registration is rejected, regardless of email case. |
| `Login_ValidCredentials_ReturnsJwtWithSubRoleAndIssuer` | The JWT carries the user id, issuer, audience and role, and has a future expiry. |
| `Login_WrongPassword_ReturnsNull` | A wrong password yields no token. |
| `Login_UnknownUser_ReturnsNull` | An unknown email yields no token. |
| `PasswordHasher_VerifiesCorrectAndRejectsWrong_WithUniqueSalts` | Correct password verifies, wrong or malformed input fails, and the same password gives different hashes (random salt). |

### Catalogue (`BookServiceTests`, 7 tests)
| Test | Verifies |
|------|----------|
| `Search_FiltersByTitleOrAuthor_CaseInsensitive` | Keyword search matches title or author without regard to case. |
| `Search_AppliesCategoryFormatAndPriceFilters` | Category, format and price-range filters combine correctly. |
| `Search_SortsByPriceDescending` | Sorting works. |
| `Search_PaginatesAndClampsPageSize` | Paging returns the right slice and total, and page size is capped at 50. |
| `Get_UnknownId_ThrowsNotFound` | A missing book gives a not-found error. |
| `Create_DuplicateIsbn_ThrowsConflict` | ISBN must be unique. |
| `Create_EBook_IgnoresStockAndIsAlwaysInStock` | eBooks do not use stock and are always reported as in stock. |

### Orders (`OrderServiceTests`, 9 tests)
| Test | Verifies |
|------|----------|
| `Place_ComputesTotalServerSide_SnapshotsPrice_AndDecrementsStock` | The total is computed on the server, prices are snapshotted, and stock is reduced. |
| `Place_MergesDuplicateLinesForSameBook` | Repeated lines for one book are merged into one. |
| `Place_InsufficientStock_ThrowsAndLeavesStockUnchanged` | An oversell is rejected, with no partial changes and no order saved. |
| `Place_UnknownBook_Throws` | An unknown book id is rejected. |
| `Place_EBook_DoesNotConsumeStock` | Ordering an eBook leaves stock untouched. |
| `Cancel_RestoresStock_AndMarksCancelled` | Cancelling returns stock and sets the status to `Cancelled`. |
| `Cancel_Twice_Throws` | An order cannot be cancelled twice. |
| `GetAndCancel_OtherUsersOrder_ThrowsNotFound` | Users cannot read or cancel someone else's order. |
| `List_ReturnsOnlyCallersOrders` | Order history is scoped to the caller. |

## Not covered yet
- Controllers, JWT middleware and role authorization (HTTP-level and integration tests).
- Behaviour against a real PostgreSQL database (the InMemory provider does not enforce relational constraints or concurrency).
- Concurrent stock updates.
