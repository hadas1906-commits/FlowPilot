# FlowPilot — Event-Driven Business Automation Platform

[![CI](https://github.com/hadas1906-commits/FlowPilot/actions/workflows/ci.yml/badge.svg)](https://github.com/hadas1906-commits/FlowPilot/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![React](https://img.shields.io/badge/React-TypeScript-149ECA)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Event--Driven-FF6600)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)

**FlowPilot** is an event-driven business automation platform built to demonstrate production-oriented backend, cloud and DevOps skills beyond a typical CRUD application.

A user creates a business request in a React dashboard. The ASP.NET Core API persists it in PostgreSQL and publishes a `request.created` event to RabbitMQ. A separate .NET Worker Service consumes the event, evaluates active workflow rules, executes matching actions, and records each important decision in an audit log.

## Portfolio highlights

- **Event-driven architecture** with RabbitMQ and asynchronous background processing
- **ASP.NET Core / .NET 9** API with Entity Framework Core and PostgreSQL
- **React + TypeScript** operations dashboard
- **Rule engine** using data-driven trigger, condition and action definitions
- **Auditable automation** with a clear trail of rule evaluations and executed actions
- **Docker Compose** for a reproducible multi-service local environment
- **Automated testing** with xUnit
- **GitHub Actions CI** that builds the backend and frontend and runs the tests on every push

## Architecture

```mermaid
flowchart LR
    UI[React + TypeScript Dashboard] -->|REST| API[ASP.NET Core API]
    API --> DB[(PostgreSQL)]
    API -->|request.created| MQ[RabbitMQ]
    MQ --> WORKER[.NET Worker Service]
    WORKER --> RULES[Workflow Rule Evaluation]
    RULES --> ACTIONS[Create Task / Mark for Review]
    ACTIONS --> DB
    WORKER --> AUDIT[Audit Log]
    AUDIT --> DB
```

The API is responsible for request intake, persistence and event publication. Workflow execution happens asynchronously in the Worker so that user-facing request handling is not coupled to automation processing.

More detail: [Architecture documentation](docs/ARCHITECTURE.md)

## MVP features

- Operations dashboard
- Create business requests
- Data-driven workflow definitions
- Trigger: `request.created`
- Conditions on amount, status and customer name
- Background evaluation through RabbitMQ
- Create-task automation action
- Mark-for-review automation action
- Pause and activate workflows
- Complete generated tasks
- Audit trail for requests, conditions and actions
- Responsive React UI
- PostgreSQL persistence
- Docker Compose environment
- xUnit tests for the rule evaluator
- GitHub Actions CI for backend, worker, tests and frontend

## Tech stack

| Layer | Technologies |
|---|---|
| Frontend | React, TypeScript, Vite |
| API | C# / .NET 9, ASP.NET Core Minimal APIs |
| Persistence | PostgreSQL, Entity Framework Core, Npgsql |
| Async processing | .NET Worker Service, RabbitMQ |
| Testing | xUnit |
| DevOps | Docker, Docker Compose, GitHub Actions |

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
│   ├── ARCHITECTURE.md
│   └── INTERVIEW-TALKING-POINTS.md
├── .github/workflows/ci.yml
├── docker-compose.yml
├── .env.example
└── README.md
```

## Quick start with Docker

Prerequisite: Docker Desktop with Docker Compose.

```bash
git clone https://github.com/hadas1906-commits/FlowPilot.git
cd FlowPilot
cp .env.example .env
docker compose up --build
```

Open:

- Frontend: `http://localhost:4173`
- API: `http://localhost:8080`
- OpenAPI document: `http://localhost:8080/openapi/v1.json`
- RabbitMQ management: `http://localhost:15672`

RabbitMQ credentials are configured through `.env`.

## Demo scenario

The application seeds a workflow that demonstrates the end-to-end architecture:

> **When** a new request is created  
> **If** the amount is greater than 5,000  
> **Then** create a `Manager approval required` task

Try it:

1. Open the dashboard.
2. Create a request with an amount such as `7200`.
3. The API saves the request and publishes `request.created`.
4. RabbitMQ delivers the event to the Worker.
5. The Worker evaluates the active workflow.
6. A manager approval task is created.
7. The audit log records the condition result and action.

Create another request below 5,000 to demonstrate a rule that is evaluated but does not match.

## API example

```http
POST /api/requests
Content-Type: application/json

{
  "customerName": "Northwind Ltd.",
  "email": "ops@northwind.test",
  "amount": 7200
}
```

A workflow can also be created through the API:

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

## Tests

```bash
dotnet test backend/FlowPilot.Tests/FlowPilot.Tests.csproj
```

The rule evaluator is isolated from infrastructure so business-rule behavior can be tested independently.

## Continuous integration

The CI workflow runs on pushes and pull requests to `main` and performs:

- API restore and build
- Worker restore and build
- xUnit tests
- Frontend dependency installation and production build

The latest `main` build is represented by the CI badge at the top of this page.

## Engineering decisions

### Why a Worker Service?

Workflow execution happens outside the HTTP request path. This keeps API requests focused on intake and persistence and provides a natural boundary for background processing, retry strategies and independent scaling.

### Why RabbitMQ?

RabbitMQ creates an asynchronous boundary between request intake and automation processing. The API can publish an event while the Worker handles the business workflow separately.

### Why not split everything into microservices?

This project uses a focused architecture: separate API and Worker processes with a shared domain and database. It demonstrates asynchronous systems without adding unnecessary operational complexity solely for the sake of using a microservices label.

## Production hardening roadmap

The current API saves the request and then publishes the event. A production version should introduce the **transactional outbox pattern** so database persistence and event delivery cannot diverge after a process failure.

Additional improvements:

- Transactional outbox and retry policy
- Dead-letter queue
- Authentication and organization/tenant isolation
- Workflow builder with multiple conditions and actions
- Webhook and email actions
- Idempotency for API requests and queue consumers
- OpenTelemetry metrics and distributed tracing
- Terraform infrastructure
- Managed PostgreSQL and secret management
- Versioned EF Core migrations instead of `EnsureCreated`

## Interview summary

> Built FlowPilot, an event-driven business automation platform using ASP.NET Core, React/TypeScript, PostgreSQL, RabbitMQ and a .NET Worker Service. Designed asynchronous request processing, data-driven workflow rules, auditable automation actions, Docker Compose local infrastructure, automated tests and GitHub Actions CI.

For a concise technical explanation: [Interview talking points](docs/INTERVIEW-TALKING-POINTS.md)
