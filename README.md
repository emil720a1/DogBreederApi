# DogBreederApi

DogBreederApi is an ASP.NET Core Web API built using Clean Architecture and Domain-Driven Design (DDD) principles. It provides endpoints for dog breeders to manage litters, with a premium React + TypeScript frontend dashboard.

## Architecture

The solution follows Clean Architecture, ensuring separation of concerns:
- **src/DogBreederApi/Domain**: Contains enterprise logic and types (Entities, Interfaces, Exceptions, Enums).
- **src/DogBreederApi/Application**: Contains business logic, DTOs, and application services (LitterAppService).
- **src/DogBreederApi/Infrastructure**: Contains data access logic (Entity Framework Core, SQLite) and external service implementations (MockNotificationService, Swagger filters).
- **src/DogBreederApi/Controllers**: Contains the presentation layer (REST API endpoints).
- **frontend/**: React + TypeScript SPA built with Vite. Premium dark-themed dashboard with Glassmorphism UI.

## Technologies
- .NET 8, Entity Framework Core (SQLite)
- React 19, TypeScript, Vite
- Nginx (production reverse proxy)
- Docker & Docker Compose
- Swagger / OpenAPI
- xUnit, Moq, FluentAssertions

## Quick Start (Docker) — One Command 🚀

The easiest way to run everything:

```bash
docker compose up --build
```

- **Frontend:** http://localhost:3000
- **Backend API:** http://localhost:5030
- **Swagger UI:** http://localhost:5030/swagger

> Nginx in the frontend container automatically proxies `/api/` requests to the backend — no CORS issues.

## Local Development

### 1. Run the Backend

```bash
cd src/DogBreederApi
dotnet run
```

The API will start on `http://localhost:5030`. Swagger UI is available in the Development environment.

### 2. Run the Frontend

```bash
cd frontend
npm install
npm run dev
```

The React app will start on `http://localhost:5173` with Hot Module Replacement (HMR).

### 3. Run Unit Tests

```bash
dotnet test
```

## Authentication

All endpoints require authorization via a custom HTTP Header:
- `X-Breeder-Id`: Must be a valid GUID representing the breeder.

For testing, use the seed breeder: `aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa`

This header is integrated into both the Swagger UI and the frontend dashboard login form.

## Key Features
- **Atomic Publish Flow**: Uses EF Core `ExecuteUpdateAsync` to prevent race conditions on concurrent publish requests.
- **CurrentBreederContext**: Middleware-based breeder identification (replaces manual header parsing in controllers).
- **Transaction Safety**: Proper `try/catch` with explicit rollback; `DomainException` passthrough pattern prevents double-rollback crashes.
- **Premium Frontend**: Dark-themed glassmorphism dashboard with status badges, pagination, and real-time publish feedback.
