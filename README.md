# DogBreederApi

DogBreederApi is an ASP.NET Core Web API built using Clean Architecture and Domain-Driven Design (DDD) principles. It provides endpoints for dog breeders to manage litters.

## Architecture

The solution follows Clean Architecture, ensuring separation of concerns:
- **src/DogBreederApi/Domain**: Contains enterprise logic and types (Entities, Interfaces, Exceptions, Enums).
- **src/DogBreederApi/Application**: Contains business logic, DTOs, and application services (LitterAppService).
- **src/DogBreederApi/Infrastructure**: Contains data access logic (Entity Framework Core, SQLite) and external service implementations (MockNotificationService, Swagger filters).
- **src/DogBreederApi/Controllers**: Contains the presentation layer (REST API endpoints).

## Technologies
- .NET 8
- Entity Framework Core (SQLite)
- Swagger / OpenAPI
- xUnit, Moq, FluentAssertions

## Getting Started

1. **Build the solution:**
   ```bash
   dotnet build
   ```

2. **Run the API:**
   ```bash
   cd src/DogBreederApi
   dotnet run
   ```
   The Swagger UI will be automatically opened in your default browser.

3. **Run Unit Tests:**
   ```bash
   dotnet test
   ```

## Authentication

Certain endpoints require authorization via a custom HTTP Header:
- `X-Breeder-Id`: Must be a valid GUID representing the breeder. This header is integrated into the Swagger UI for easy testing.
