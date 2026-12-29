# Ridgeline Quote Approvals

## Repository

<https://github.com/devsergioherrera/ridgeline-quote-approvals>

## How to Run

Start the service and the mock stock API (needs Docker):

```bash
docker compose up -d --build
```

Open <http://localhost:5080/swagger>, click **Authorize** and enter a user id: `S01` to `S03` (specialists), `U01` to `U03` (regional managers), `U04` (backup director) or `U05` (VP).

Process the 10 sample drafts and write `outputs/routing_results.json`:

```bash
curl -X POST -H "X-User-Id: S01" http://localhost:5080/drafts/import-sample
```

Run the tests (needs the .NET 10 SDK):

```bash
dotnet test tests
```

## Approach

- **Structure:** hexagonal. `core/Domain` holds the rules, `core/Application` the pipelines and ports, and `apps` the adapters (database, ERP, stock API, HTTP).
- **Save first, check later:** a draft is saved in one transaction with the status `Received`. A worker finds quotes by status and runs the right pipeline.
- **Draft received:** duplicate, price, stock, flags, route, specialist.
- **Approver required:** after the specialist signs, price, stock, flags and route run again with current data. A new problem sends the quote back to a specialist. Otherwise the approver is assigned.
- **Pricing:** contract price if valid today, list price otherwise. The effective discount compares the net total with the list total, so a 12% proposal can need a manager (DQ-24107 reaches 15.38%).
- **Rules:** they live in the `RULE` and `RULE_CONDITION` tables and change through `PUT /rules/{id}`.
- **Stubbed:** the ERP is a CSV export, the stock API is the supplied mock, sign-in is a header, and quotes cannot be edited. An edit would record before and after values, then return the quote to `Received` to be priced and routed again.
- **Most important decision:** the quote's status is the queue. Nothing is lost in a crash, and repeating a request changes nothing.

## Reliability

- **Stock API:** each attempt has a timeout, with up to 4 retries and exponential backoff. After that the quote is flagged `stock unavailable after retries` and continues to a specialist.
- **Old data:** stock older than 24 hours and exports older than 36 hours raise flags. If the export cannot be read, the last copy is used.
- **Duplicates:** the same RFQ and lines within 24 hours become `Duplicate`, with no approval request. A repeated `draft_id` returns the existing quote.
- **Double approvals:** each quote has a version, so only one of two simultaneous decisions is saved.
- **Roles:** only a specialist can sign the first step, and only the assigned approver the second. Rules can be changed by `U04` and `U05`.
- **Audit:** every action stores who, what, when and before/after values. Database triggers block updates and deletes. Search it with `GET /audit`.
- **Two clocks:** the policy uses a fixed time (October 12, 2026, 09:30 Central), which `PUT /clock` changes. Audit and metrics use the real time.

## Production

```mermaid
flowchart LR
  SAP[(SAP)] -->|nightly export| RDB[(Reporting database)]
  RDB -->|read only| API
  STOCK[Stock API] -->|read only| API
  AI[Extraction service] -->|draft quotes| API
  USERS[Specialists and managers] -->|single sign-on| API
  API[Quote approvals service] --> DB[(PostgreSQL: quotes, rules, audit)]
  API --> MON[Monitoring and alerts]
```

- **Deployment:** a container near the reporting database, with PostgreSQL instead of SQLite. The database account for reporting data is read-only, and no code path writes to SAP.
- **Security:** company single sign-on replaces the `X-User-Id` header, and `PolicyClock__AllowChanges` is off.
- **Monitoring:** time from received to approved (`GET /metrics/quotes`), quotes waiting per approver, stock API failures, and export age.
- **Changing rules:** an authorized director edits a rule through the API. It applies to the next check and the audit keeps both versions.
- **Two more weeks:** quote editing, notifications and reminders for approvers, a review screen, several workers with row locking, and tests against the real database.
