# FlowPilot Architecture

## Request flow

```text
React dashboard
      |
      | POST /api/requests
      v
ASP.NET Core API
      |
      +----> PostgreSQL (request + audit entry)
      |
      +----> RabbitMQ: request.created
                    |
                    v
             .NET Worker Service
                    |
                    +--> Load active workflows
                    +--> Evaluate conditions
                    +--> Execute action
                    +--> Save task/status/audit
                              |
                              v
                         PostgreSQL
```

## Why this architecture

- The API remains responsive because workflow execution happens outside the HTTP request.
- RabbitMQ creates a clear asynchronous boundary between intake and processing.
- Rules are data-driven rather than hard-coded into the request endpoint.
- The audit log records decisions and actions for explainability.
- The domain evaluator is isolated and unit-testable.
- Docker Compose makes the entire stack reproducible locally.

## MVP boundaries

The current MVP intentionally supports a small rule vocabulary:

- Trigger: `request.created`
- Fields: `amount`, `status`, `customerName`
- Operators: numeric comparisons plus string equals/contains
- Actions: `createTask`, `markForReview`

The narrow scope makes the architecture easy to demonstrate while leaving clear extension points.

## Production improvements

1. Replace `EnsureCreated` with versioned EF Core migrations.
2. Add an outbox pattern so database commits and event publication are reliable as one business operation.
3. Add authentication/authorization and tenant isolation.
4. Add idempotency keys for incoming requests and processed queue messages.
5. Add dead-letter queues and retry policies.
6. Add OpenTelemetry metrics, traces and structured logging.
7. Add secret management and managed cloud services.
