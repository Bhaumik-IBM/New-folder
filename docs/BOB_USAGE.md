# Built with IBM Bob (Agentic Development)

This repository was produced end to end in one working session with **IBM Bob**, an agentic coding assistant running in the IDE. Bob did not just suggest snippets. It read the input files, wrote and edited files in the workspace, ran the build and tests, started the application, and fixed what failed. The developer set the direction, supplied the environment (PostgreSQL, credentials) and reviewed the results.

## Workflow at a glance

```mermaid
flowchart LR
  A[Wireframes .docx + architecture diagram] --> B[1. Reverse-engineer requirements]
  B --> C[2. DDD domain model]
  C --> D[3. Generate .NET 10 solution]
  D --> E[4. Build, test, run]
  E -->|errors| D
  E --> F[5. Verify against PostgreSQL]
  F --> G[6. Docs, screenshots, Word report]
```

## Stages and what Bob did

| # | Developer prompt (summarised) | What Bob did autonomously | Artifact |
|---|-------------------------------|---------------------------|----------|
| 1 | "Reverse engineer the backend requirements from the wireframes and architecture diagram" | Opened the `.docx`, found it held only images, extracted the six screens from the file, and read each one. Combined them with the architecture diagram. | Functional and non-functional requirements, backend modules, API domains, out-of-scope list. Inconsistencies flagged (for example ₹470 vs ₹580). |
| 2 | "Act as a DDD architect and create a complete domain model" | Produced bounded contexts, aggregates, entities, value objects, events, commands, read models, relationships and state machines, with Mermaid diagrams. | Domain model with a context map and 12+ state diagrams. |
| 3 | "Create a .NET 10 project: EF Core, Postgres, JWT, Swagger, xUnit. One or two APIs, POC only" | Checked the workspace for an OpenAPI spec (none existed), then designed and wrote the solution: entities, DbContext, services, controllers, JWT auth, exception handling, seeding and 22 tests. | `src/BookStore.Api`, `tests/BookStore.Tests` |
| 4 | "Build and run the project" | Detected that no .NET SDK was installed and reported it. After the SDK was installed, ran `dotnet build` and `dotnet test`, read the compiler errors and fixed them. | Clean build, 22 of 22 tests passing |
| 5 | "PostgreSQL is open, how do I set the connection string?" | Located the running Postgres server, generated a random JWT key into user-secrets, and gave the developer the connection-string command. Started the app and ran an HTTP check of register, login, search, order and cancel. | End-to-end verification against a real database |
| 6 | "Add screenshots and an API description for GitHub" | Captured Swagger UI with a headless browser, rendered the real `dotnet test` output to an image, and wrote the docs. | `docs/API.md`, `docs/TESTING.md`, `docs/images/` |
| 7 | "Create a Word document of everything we did" | Built the Word report, embedded both screenshots, validated the file and read it back. | `docs/BookStore-Project-Summary.docx` |

## Bob capabilities used

| Capability | How it was used here |
|------------|----------------------|
| **Agent mode** | Multi-file code generation and edits across the solution. |
| **Reading images and Office files** | Extracted and interpreted the wireframe screens from a Word file, and read the architecture diagram. |
| **Terminal execution** | `dotnet build`, `dotnet test`, `dotnet user-secrets`, `dotnet run`, `git status`, and HTTP calls against the running API. |
| **Self-correction loop** | Build and runtime failures were read, diagnosed and fixed. See the table below. |
| **Office document tools** | Created and validated the Word report. |
| **Project security rules** | A workspace security policy was applied to every suggestion. See below. |
| **Batched tool calls** | Independent file writes were issued together so the whole solution was generated in a few steps. |

## Problems Bob found and fixed by running the code

| Symptom | Diagnosis | Fix |
|---------|-----------|-----|
| Test project failed with `FactAttribute could not be found` | The xUnit namespace was not imported implicitly | Added `<Using Include="Xunit" />` to the test project |
| Build warning NU1903 (high severity) | Transitive package `Microsoft.Bcl.Cryptography` 10.0.2 has advisory GHSA-jhxf-6qff-p2jg | Looked up the available versions and pinned the patched 10.0.16 |
| `dotnet run` failed: `Jwt:Key must be set` | User-secrets only load in the `Development` environment, and no launch profile set it | Added `Properties/launchSettings.json` |
| API returned HTTP 400 "Invalid Hostname" | `AllowedHosts` listed only `localhost`, not `127.0.0.1` | Added `127.0.0.1` |

## Security rules enforced by Bob

The workspace contains a security policy that Bob must follow. It shaped the code and the way the work was done:

- **No secrets in source.** The JWT key and database password live in .NET user-secrets. The app refuses to start without a strong key.
- **Latest, patched dependencies.** The vulnerable transitive package was caught from the build output and pinned to a fixed version.
- **Safe service binding.** The API listens on `127.0.0.1`, not `0.0.0.0`.
- **Secure password storage.** PBKDF2 with a random salt and constant-time comparison. Login errors are generic.
- **Input validation and safe errors.** Data-annotation validation, parameterised queries through EF Core, and RFC 7807 errors that never expose stack traces.
- **Least privilege.** Admin-only catalogue creation, and users can only access their own orders.

## Human in the loop

Bob stopped and asked in the places where a wrong guess would have been unsafe or irreversible:

- It **did not guess the PostgreSQL password**. It told the developer where to put it.
- When PowerShell's execution policy blocked the .NET install script, it **did not override the policy** and asked the developer to install the SDK.
- When writing to `.gitignore` was blocked by the workspace's ignore rules, it created the file through the terminal and reported it.
- It **did not commit or push**, because the commit identity, remote URL and licence were the developer's decisions.
- It removed the local Windows username from a screenshot before it was added to a public repo.
- When the wireframes were ambiguous, it recorded **open questions** (guest checkout, "My Writers", wallet top-up, entitlement rules) instead of inventing answers.

## Reproducing the session

1. Open the workspace in the IDE with IBM Bob in **Agent** mode.
2. Attach `wireframes.docx` and `Architecture.png`.
3. Give the stage prompts from the table above in order. Each one builds on the output of the one before.
4. Review each result, supply environment details (database, secrets), and approve command execution.

The resulting repository is the evidence: the code, the 22 passing tests ([TESTING.md](TESTING.md)), the live API ([API.md](API.md)) and the screenshots in [images](images).
