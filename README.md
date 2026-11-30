# SubPay - Enterprise Subscription & Financial Billing Platform

[![SubPay CI/CD](https://github.com/pjsmorgado/SubPay/actions/workflows/ci.yml/badge.svg)](https://github.com/pjsmorgado/SubPay/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-blue.svg)
![C# 12](https://img.shields.io/badge/C%23-12.0-blue.svg)
![Architecture](https://img.shields.io/badge/Architecture-Clean%20%2F%20DDD%20%2F%20CQRS-brightgreen.svg)
![Docker](https://img.shields.io/badge/Docker-Containers-blue.svg)
![Azure](https://img.shields.io/badge/Cloud-Microsoft%20Azure-blue.svg)

**SubPay** is a cloud-native, high-resilience SaaS subscription and recurring billing platform engineered with modern **.NET 8**, **Clean Architecture**, and **Domain-Driven Design (DDD)**. 

The system implements a decoupled microservices architecture with pure **CQRS** (Command Query Responsibility Segregation), asynchronous event-driven messaging via **RabbitMQ**, sub-millisecond distributed caching with **Redis**, enterprise scheduling using **Quartz.NET**, and fully automated **CI/CD** deploying directly to **Microsoft Azure (Sweden Central)**.

---

## 🏛️ Architecture Overview

The solution adheres strictly to Clean Architecture principles, ensuring the Domain Core remains 100% agnostic of external frameworks, databases, or transport protocols.

┌─────────────────────────────────────────┐
│             Clients / Web               │
└────────────────────┬────────────────────┘
				   │ HTTP / JSON
				   ▼
┌─────────────────────────────────────────┐
│               SubPay.API                │
│   (Minimal APIs, Middlewares, Auth)     │
└─────────────┬───────────────────────────┘
			│ MediatR (Commands/Queries)
			▼
┌───────────────────────────────────────────────────────────────────────────┐
│ SubPay.Core │
│ ┌─────────────────────────┐ ┌───────────────────────────────────────┐ │
│ │ Domain Model │ │ Use Cases (CQRS) │ │
│ │ - Rich Entities (DDD) │ │ - MediatR Handlers & Pipelines │ │
│ │ - Invariants & States │ │ - FluentValidation Interceptors │ │
│ │ - Integration Events │ │ - Pure Interfaces (Repository, Bus) │ │
│ └─────────────────────────┘ └───────────────────────────────────────┘ │
└───────────────────────▲───────────────────────────────────▲───────────────┘
│ │
┌──────────────────┴─────────────────┐ │
│ Implements Persistence & Messaging │ │
▼ │ │
┌───────────────────────────────┐ │ │
│ SubPay.Infrastructure │ │ │
│ - EF Core 8 (Write Stack) │ │ │
│ - Dapper (Read Stack) │ │ │
│ - Redis Cache-Aside Service │ │ │
│ - RabbitMQ AMQP Event Bus │ │ │
│ - Quartz.NET Background Jobs │ │ │
└──────────────┬────────────────┘ │ │
│ Integration Events │ Integration │
│ (AMQP Topic Exchange) │ Events Contract │
▼ │ │
┌───────────────────────────────┐ │ │
│ SubPay.BillingWorker ├──────────┴─────────────────┘
│ (Autonomous Microservice) │
│ - AMQP Consumer (Fair QoS) │
│ - Manual Ack/Nack Resilience │
│ - Invoicing Engine Simulation │
└───────────────────────────────┘		

---

## 🚀 Key Architectural & Engineering Highlights

### 1. Pure CQRS (Command Query Responsibility Segregation)
* **Write Stack (Commands):** Powered by **Entity Framework Core 8** with **Fluent API** mappings (`IEntityTypeConfiguration<T>`). All domain state changes are strictly driven by Rich Domain Entities enforcing domain invariants (no anemic models, zero setters leakage).
* **Read Stack (Queries):** Powered by **Dapper (Micro-ORM)** executing raw, tuned SQL directly to read-only DTOs. Employs batched single-roundtrip queries (`QueryMultipleAsync`) to halve network latency and deterministic `OFFSET/FETCH` pagination.

### 2. High-Performance Distributed Caching (Redis)
* Implements the **Cache-Aside Pattern** via a strongly-typed `ICacheService` abstraction.
* Eliminates GC Gen 0 pressure through `static readonly JsonSerializerOptions` reflection caching.
* Enforces **Proactive Cache Invalidation** across all state-mutating commands (`Create`, `Activate`, `Cancel`, `Delete`), guaranteeing zero stale data for financial dashboards.

### 3. Event-Driven Microservices (RabbitMQ)
* Producer-Consumer architecture communicating over **AMQP 0-9-1**.
* Persistent singleton TCP connections (`IConnection`) with lightweight multiplexed virtual channels (`IChannel`).
* Durable **Topic Exchanges** (`subpay.events`) and persistent queues.
* Consumer resilience powered by **Fair Dispatching** (`BasicQosAsync(prefetchCount: 1)`) and **Manual Acknowledgment** (`BasicAckAsync` / `BasicNackAsync` with DLQ readiness).

### 4. Resilient Background Processing (Quartz.NET)
* Enterprise background workers using `IJob` and `[DisallowConcurrentExecution]`.
* Calendar-based Cron scheduling (`0 0 0 * * ?` for midnight daily execution).
* Implements **Explicit DI Scoping** (`IServiceScopeFactory`) to safely execute scoped services (`DbContext`, repositories) without captive dependency memory leaks.
* Native **Graceful Shutdown** (`WaitForJobsToComplete = true`).

### 5. Automated Testing & Verification
* **12+ Unit Tests** executing in under 20 milliseconds using **xUnit**, **FluentAssertions**, and **NSubstitute**.
* Comprehensive coverage across domain invariants, temporal boundary validations, and MediatR Command Handlers using argument matchers (`Arg.Is<T>`) and spy verification (`Received` / `DidNotReceive`).

### 6. Observability, Security & Production Readiness
* **Structured Logging:** Powered by **Serilog** outputting structured JSON properties.
* **Distributed Tracing:** Custom `CorrelationIdMiddleware` injecting `X-Correlation-ID` across HTTP response headers and Serilog's `LogContext`.
* **Standardized Error Handling:** Global exception handling via `IExceptionHandler` mapping failures to **RFC 7807 (`ProblemDetails`)**.
* **Health Check Probes:** Dual-probe orchestration separating **Liveness** (`/health/live` - in-memory process heartbeat) from **Readiness** (`/health/ready` - physical connectivity to SQL Server and Redis).
* **Security:** JWT Bearer authentication with zero clock tolerance (`ClockSkew = TimeSpan.Zero`), RBAC with Claims, and constant-time PBKDF2-SHA512 password hashing.

### 7. Cloud DevOps & Automated CI/CD
* Multi-job **GitHub Actions** YAML pipeline running on Linux containers:
  1. `build-and-test`: Automated release compilation and unit testing execution.
  2. `deploy-to-azure`: Test-gated continuous deployment directly to **Azure App Service** and **Azure SQL Database** in Sweden Central.

---

## 🛠️ Tech Stack

* **Language / Platform:** C# 12, .NET 8 (LTS)
* **API Paradigm:** ASP.NET Core Minimal APIs
* **Mediation & Validation:** MediatR, FluentValidation
* **Persistence & ORM:** Entity Framework Core 8, Dapper, SQL Server
* **Messaging / Broker:** RabbitMQ (`RabbitMQ.Client` v7+)
* **Distributed Cache:** Redis (`StackExchange.Redis`)
* **Background Scheduling:** Quartz.NET
* **Testing:** xUnit, FluentAssertions, NSubstitute
* **Observability:** Serilog, ASP.NET Core Health Checks
* **DevOps & Cloud:** Docker, GitHub Actions CI/CD, Microsoft Azure (App Services, Azure SQL)

---

## 💻 Running Locally

### Prerequisites
* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### 1. Start Infrastructure Containers (SQL Server & Redis & RabbitMQ)
```bash
# Run SQL Server
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrongPassword123!" -p 1433:1433 --name subpay-sql -d mcr.microsoft.com/mssql/server:2022-latest

# Run Redis
docker run -d --name subpay-redis -p 6379:6379 redis:alpine

# Run RabbitMQ with Management UI
docker run -d --name subpay-rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management-alpine

dotnet ef database update --project SubPay.Infrastructure --startup-project SubPay.API

dotnet test

# Run the API
dotnet run --project SubPay.API

# In a separate terminal, run the Billing Worker Microservice
dotnet run --project SubPay.BillingWorker

Swagger UI: http://localhost:5035/swagger (or configured port)
RabbitMQ Dashboard: http://localhost:15672 (Credentials: guest / guest)
Readiness Health Check: http://localhost:5035/health/read