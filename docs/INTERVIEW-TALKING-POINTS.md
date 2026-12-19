# Interview talking points

## 30-second explanation

FlowPilot is an event-driven business automation platform. A React client sends a business request to an ASP.NET Core API. The API stores the request in PostgreSQL and publishes a `request.created` event to RabbitMQ. A separate .NET Worker consumes the event, loads active workflow definitions from the database, evaluates their conditions and executes matching actions such as creating a review task. Every decision is written to an audit log.

## Engineering decisions to explain

### Why use a worker instead of executing the rule inside the API?
It keeps request handling fast and separates user-facing traffic from background automation. It also gives the system a natural place to add retries and scaling later.

### Why RabbitMQ?
It creates an asynchronous boundary between the API and worker. The API publishes the event and the worker can process it independently.

### Why not microservices everywhere?
For a portfolio MVP, the API and worker are separate processes but share a simple domain and database. This demonstrates asynchronous architecture without adding unnecessary operational complexity.

### What is the biggest reliability limitation?
The API currently saves the request and then publishes the event. In production, an outbox pattern should be added so a process crash cannot leave a saved request without a published event.

### What would you deploy next?
Containerize all services, run CI on every PR, use a managed PostgreSQL service, add cloud secret management, and deploy API/worker as independent containers.
