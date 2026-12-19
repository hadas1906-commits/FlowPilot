# FlowPilot — Event-Driven Business Automation Platform

FlowPilot is a portfolio project that demonstrates how a business request can move through an asynchronous automation pipeline instead of being handled manually.

A user creates a request in a React dashboard. The ASP.NET Core API stores it in PostgreSQL and publishes a `request.created` event to RabbitMQ. A separate .NET Worker Service consumes the event, evaluates active workflow rules, executes matching actions, and records every important step in an audit log.

## Why this project exists

The goal is to demonstrate production-oriented engineering skills that are different from a typical CRUD application:

- asynchronous/event-driven processing
- ASP.NET Core API design
- background workers
- PostgreSQL persistence
- RabbitMQ messaging
- Dockerized multi-service development
- automated tests
- GitHub Actions CI
- auditability and explainable business rules

## Architecture

```text
React + TypeScript
       |
       | REST
       v
ASP.NET Core API ---------> PostgreSQL
       |
       | request.created
       v
    RabbitMQ
       |
       v
.NET Worker Service ------> PostgreSQL
       |
       +--> evaluate workflow
       +--> create task / update status
       +--> write audit entry
```

More detail: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## MVP features

- Operations dashboard
- Create business requests
- Data-driven workflow definitions
- Trigger: `request.created`
- Conditions on amount, status and customer name
- Background evaluation through RabbitMQ
- Create-task automation action
- Mark-for-review automation action
- Pause/activate workflows
- Complete generated tasks
- Audit trail for requests, conditions and actions
- Responsive React UI
- PostgreSQL database
- Docker Compose setup
- xUnit tests for the rule evaluator
- GitHub Actions CI for backend, worker, tests and frontend

## Tech stack

### Frontend
- React
- TypeScript
- Vite
- CSS

### Backend
- C# / .NET 9
- ASP.NET Core Minimal APIs
- Entity Framework Core
- Npgsql

### Async processing
- .NET Worker Service
- RabbitMQ

### Data and DevOps
- PostgreSQL
- Docker / Docker Compose
- GitHub Actions
- xUnit

## Repository structure

```text
FlowPilot/
├── backend/
│   ├── FlowPilot.Api/
│   ├── FlowPilot.Domain/
│   ├── FlowPilot.Infrastructure/
│   ├── FlowPilot.Worker/
│   └── FlowPilot.Tests/
├── frontend/
├── docs/
├── .github/workflows/ci.yml
├── docker-compose.yml
├── .env.example
└── README.md
```

## Run with Docker

Prerequisites: Docker Desktop with Docker Compose.

```bash
git clone <your-repository-url>
cd FlowPilot
cp .env.example .env
docker compose up --build
```

Open:

- Frontend: `http://localhost:4173`
- API: `http://localhost:8080`
- OpenAPI document: `http://localhost:8080/openapi/v1.json`
- RabbitMQ management: `http://localhost:15672`

RabbitMQ credentials come from `.env`.

## Demo flow

The application seeds one workflow:

> When a new request has an amount greater than 5,000, create a `Manager approval required` task.

To demonstrate the architecture:

1. Open the dashboard.
2. Create a request with an amount such as `7200`.
3. The API stores the request and publishes a queue event.
4. The worker consumes the event.
5. The rule evaluates to true.
6. A task appears in the dashboard.
7. The audit log shows the request, queue publication, condition result and action.

Then create another request below 5,000 and show that the condition is evaluated but no task is created.

## API examples

Create a request:

```http
POST /api/requests
Content-Type: application/json

{
  "customerName": "Northwind Ltd.",
  "email": "ops@northwind.test",
  "amount": 7200
}
```

Create a workflow:

```http
POST /api/workflows
Content-Type: application/json

{
  "name": "Large request review",
  "description": "Escalate high-value requests",
  "conditionField": "amount",
  "conditionOperator": "greaterThan",
  "conditionValue": "10000",
  "actionType": "createTask",
  "taskTitle": "Senior approval required"
}
```

## Automated tests

```bash
dotnet test backend/FlowPilot.Tests/FlowPilot.Tests.csproj
```

The domain tests validate rule behavior independently from infrastructure.

## CI

`.github/workflows/ci.yml` runs on pushes and pull requests to `main` and performs:

- backend restore/build
- worker restore/build
- xUnit tests
- frontend dependency install/build

## Engineering trade-offs

This repository is intentionally a focused MVP rather than a fake enterprise system.

The current API saves the business request and then publishes the queue event. A production version should use the **transactional outbox pattern** so database persistence and event delivery cannot diverge after a process failure.

The MVP also uses `EnsureCreated` to make the demo easy to start. Production deployment should use versioned EF Core migrations.

## Good next improvements

- Transactional outbox + retry policy
- Dead-letter queue
- Authentication and organization/tenant isolation
- Workflow builder with multiple conditions and actions
- Webhook/email actions
- Idempotency for API requests and queue consumers
- OpenTelemetry metrics and tracing
- Terraform cloud infrastructure
- Managed PostgreSQL + secret management

## Interview summary

> Built FlowPilot, an event-driven business automation platform using ASP.NET Core, React/TypeScript, PostgreSQL, RabbitMQ and a .NET Worker Service. Designed asynchronous request processing, data-driven workflow rules, auditable automation actions, Docker Compose local infrastructure, unit tests and GitHub Actions CI.

See [docs/INTERVIEW-TALKING-POINTS.md](docs/INTERVIEW-TALKING-POINTS.md) for a short interview explanation.
