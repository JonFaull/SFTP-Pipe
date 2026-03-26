# SftpPipe

A payment integration platform built in .NET 10 that demonstrates how financial institutions exchange data via SFTP file processing. A simulated bank drops a CSV payment file onto an SFTP server, and the platform receives it, parses it, normalises it, and posts each transaction to an internal ledger API.

Built as a portfolio project to demonstrate enterprise integration patterns including the adapter pattern, outbox pattern, idempotent consumers, and event-driven architecture using RabbitMQ.

---

## Architecture

```
Bank SFTP (atmoz/sftp)
        ↓
  SftpPoller        — polls /upload every 30s, publishes FileDetected to RabbitMQ
        ↓
  RabbitMQ          — message bus, decouples workers
        ↓
  TransformWorker   — downloads file, parses CSV via BankA adapter, writes to Postgres + outbox atomically
        ↓
  Postgres          — payments table + outbox table
        ↓
  LedgerWorker      — reads outbox every 10s, calls POST /ledger/payments
        ↓
  LedgerApi         — internal ledger, marks payments as posted_to_ledger = true
```

Observability is provided by Seq (structured log viewer) which receives logs from all workers.

---

## Solution structure

```
SftpPipe.sln
├── src/
│   ├── SftpPipe.Core                    # Shared models, messages, interfaces
│   ├── SftpPipe.Adapters.BankA          # CSV adapter for Bank A
│   ├── SftpPipe.Workers.SftpPoller      # SFTP polling worker
│   ├── SftpPipe.Workers.TransformWorker # File parsing and DB write worker
│   ├── SftpPipe.Workers.LedgerWorker    # Outbox relay worker
│   └── SftpPipe.LedgerApi               # Internal ledger API (minimal API)
└── tests/
    └── SftpPipe.Tests.Unit              # Unit tests for adapters
```

---

## Design decisions

### Adapter pattern
Each bank partner gets its own adapter implementing `IFileAdapter`. Bank A uses CSV, but a Bank B could use fixed-width, SEPA XML, or any other format — the pipeline never changes, only the adapter. Adding a new bank means adding one class.

```csharp
public interface IFileAdapter
{
    string Partner { get; }
    IEnumerable<PaymentRecord> Parse(Stream content);
}
```

### Outbox pattern
The TransformWorker writes to both the `payments` table and the `outbox` table in a single database transaction. This means if RabbitMQ or the Ledger API is unavailable at the moment of processing, nothing is lost — the data is safely in Postgres and will be forwarded when the downstream service recovers.

### Idempotency
Payments are inserted with `ON CONFLICT (txn_id) DO NOTHING`, so dropping the same file twice will not create duplicate records. The outbox relay can also safely retry without double-posting.

### Event-driven decoupling
The SftpPoller never calls the TransformWorker directly. It publishes a `FileDetected` event to RabbitMQ and forgets. The TransformWorker subscribes independently. This means each service scales independently and can be deployed, restarted, or replaced without touching the others.

---

## Prerequisites

- Docker Desktop
- .NET 10 SDK
- Visual Studio 2022 (or later)

---

## Running locally

### Step 1 — Start infrastructure

```bash
docker compose up sftp rabbitmq postgres seq
```

This starts the SFTP server, RabbitMQ, Postgres (with schema auto-applied), and Seq.

### Step 2 — Start the workers

In Visual Studio, set multiple startup projects (right click solution → Properties):

| Project | Action |
|---|---|
| SftpPipe.Core | None |
| SftpPipe.Adapters.BankA | None |
| SftpPipe.Tests.Unit | None |
| SftpPipe.Workers.SftpPoller | Start |
| SftpPipe.Workers.TransformWorker | Start |
| SftpPipe.Workers.LedgerWorker | Start |
| SftpPipe.LedgerApi | Start |

Hit F5. All four services start in Docker containers and connect to the infrastructure.

### Step 3 — Trigger the pipeline

The test file `testdata/BANKA_20260324.csv` is already mounted on the SFTP server. The SftpPoller will detect it within 30 seconds and the full pipeline will run automatically.

To trigger again with a new file:

```bash
copy testdata\BANKA_20260324.csv testdata\BANKA_20260325.csv
```

---

## Verify it worked

Check payments are posted in Postgres:

```bash
docker exec -it sftppipe-postgres-1 psql -U postgres -d ledger -c "SELECT txn_id, posted_to_ledger FROM payments;"
```

Or hit the Ledger API directly (port may vary — check `docker ps`):

```
GET http://localhost:32768/ledger/payments
```

---

## Observability

| Tool | URL | Credentials |
|---|---|---|
| RabbitMQ management | http://localhost:15672 | guest / guest |
| Seq log viewer | http://localhost:8081 | admin / password |

---

## Running the tests

```bash
dotnet test
```

Three unit tests cover the BankA CSV adapter — valid file parsing, amount mapping, and empty file handling.

---

## Extending the platform

To add a new bank partner:

1. Create a new class library `SftpPipe.Adapters.BankB`
2. Implement `IFileAdapter` with the partner's file format logic
3. Register it in `TransformWorker/Program.cs`:
   ```csharp
   services.AddSingleton<IFileAdapter, BankBAdapter>();
   ```
4. Add the partner's SFTP credentials to `appsettings.json`

Nothing else changes. The pipeline, the outbox, the ledger API — all untouched.

---

## Tech stack

| Technology | Purpose |
|---|---|
| .NET 10 | Application framework |
| MassTransit + RabbitMQ | Message bus and consumer framework |
| Npgsql + Dapper | Postgres data access |
| SSH.NET | SFTP client |
| CsvHelper | CSV parsing |
| Serilog + Seq | Structured logging |
| Docker + Docker Compose | Local infrastructure |
| xUnit | Unit testing |