# Order Management API

## Project Overview

Order Management API is an ASP.NET Core Web API application developed as part of the Bizgurukul Backend Developer (.NET) technical assignment.

The application provides secure order management functionality, including user authentication, product management, order placement, order tracking, cancellation, and order status management.

The solution follows a layered architecture with separation of concerns, repository pattern, Unit of Work, Entity Framework Core, and JWT-based authentication.

## Technologies Used

- ASP.NET Core Web API (.NET 8)
- C#
- Entity Framework Core 8
- SQL Server
- JWT Authentication
- Role-Based Authorization
- Repository Pattern
- Unit of Work Pattern
- BCrypt Password Hashing
- Swagger / OpenAPI
- xUnit
- Moq

## Project Architecture

The solution is divided into the following projects:

```text
OrderManagement/
│
├── OrderManagement.API/
│   ├── Controllers/
│   ├── Middleware/
│   ├── Program.cs
│   └── appsettings.json
│
├── OrderManagement.Business/
│   ├── DTOs/
│   ├── Entities/
│   ├── Enums/
│   ├── Exceptions/
│   ├── Interfaces/
│   └── Services/
│
├── OrderManagement.DataAccess/
│   ├── Context/
│   ├── Configurations/
│   ├── Migrations/
│   ├── Repositories/
│   └── Seed/
│
└── OrderManagement.Tests/
    └── Services/
```

### Layer Responsibilities

**1. OrderManagement.API**
- Exposes REST API endpoints.
- Handles HTTP requests and responses.
- Implements authentication and authorization.
- Contains global exception middleware.

**2. OrderManagement.Business**
- Contains business entities and DTOs.
- Defines repository and service interfaces.
- Implements business rules through service classes.
- Handles order validation and status transitions.

**3. OrderManagement.DataAccess**
- Implements Entity Framework Core database access.
- Contains repository implementations.
- Implements Unit of Work.
- Handles database migrations and initial user seeding.

**4. OrderManagement.Tests**
- Contains automated unit tests.
- Uses xUnit and Moq to test business logic.

## Database Entities

The application contains four main entities:

### User
- Id
- Email
- PasswordHash
- Role

### Product
- Id
- Name
- Price
- StockQuantity

### Order
- Id
- UserId
- CreatedDate
- Status
- TotalAmount

### OrderItem
- Id
- OrderId
- ProductId
- Quantity
- UnitPrice

## Authentication and Authorization

The application uses JWT Bearer authentication.

Two user roles are supported:

- Admin
- Customer

Passwords are hashed using BCrypt.

The application seeds one Admin account and one Customer account during database initialization.

## Getting Started

### Prerequisites

Install the following:

- .NET 8 SDK
- SQL Server
- Visual Studio 2022 or later
- SQL Server Management Studio (optional)

### 1. Clone the repository

```bash
git clone <YOUR_GITHUB_REPOSITORY_URL>
cd OrderManagement
```

Replace the repository URL with your actual GitHub repository URL.

### 2. Configure the database

Update the connection string in `OrderManagement.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=OrderManagementDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Update the server name according to your SQL Server installation.

### 3. Configure User Secrets

Initialize User Secrets:

```powershell
dotnet user-secrets init --project OrderManagement.API
```

Configure the JWT secret:

```powershell
dotnet user-secrets set "JwtSettings:SecretKey" "YOUR_DEVELOPMENT_SECRET_KEY_AT_LEAST_32_BYTES" --project OrderManagement.API
```

Configure seed account credentials:

```powershell
dotnet user-secrets set "SeedUsers:AdminEmail" "admin@example.com" --project OrderManagement.API

dotnet user-secrets set "SeedUsers:AdminPassword" "YOUR_ADMIN_PASSWORD" --project OrderManagement.API

dotnet user-secrets set "SeedUsers:CustomerEmail" "customer@example.com" --project OrderManagement.API

dotnet user-secrets set "SeedUsers:CustomerPassword" "YOUR_CUSTOMER_PASSWORD" --project OrderManagement.API
```

Do not commit passwords, JWT secrets, or other credentials to GitHub.

### 4. Restore NuGet packages

```powershell
dotnet restore
```

### 5. Apply database migrations

```powershell
dotnet ef database update --project OrderManagement.DataAccess --startup-project OrderManagement.API
```

The application also runs database migration during initialization if configured through the database seeder.

### 6. Run the application

```powershell
dotnet run --project OrderManagement.API
```

Open the Swagger URL displayed in the application console.

## API Endpoints

Base route: `/api`

| HTTP Method | Endpoint | Authorization |
|---|---|---|
| POST | `/Auth/login` | Public |
| GET | `/Products` | Authenticated |
| GET | `/Products/{id}` | Authenticated |
| POST | `/Products` | Admin |
| PUT | `/Products/{id}` | Admin |
| POST | `/Orders` | Customer |
| GET | `/Orders/{id}` | Owner/Admin |
| GET | `/Orders?page=1&pageSize=10` | Customer/Admin |
| POST | `/Orders/{id}/cancel` | Owner/Admin |
| PUT | `/Orders/{id}/status` | Admin |

## Business Rules

### Order Placement

- Only authenticated customers can place orders.
- Product IDs and quantities must be valid.
- Insufficient stock prevents order placement.
- Product stock is decreased during order placement.
- Multiple entries for the same product are combined.
- Order placement is performed inside a database transaction.
- Product purchase prices are stored in OrderItem.UnitPrice to preserve historical pricing.

### Order Cancellation

- Only the order owner or Admin can cancel an order.
- Only Pending and Confirmed orders can be cancelled.
- Product stock is restored when an order is successfully cancelled.
- Conditional database updates prevent duplicate stock restoration.
- Cancellation and stock restoration are performed inside a transaction.

### Order Status Management

Only Admin users can update order status.

Allowed transitions:

```text
Pending → Confirmed → Shipped → Delivered
```

- Skipping statuses is not allowed.
- Reversing statuses is not allowed.
- Cancelled orders cannot be updated.
- Invalid status transitions return HTTP 409 Conflict.

### Pagination

Customer and Admin order history supports pagination using:

- `page`
- `pageSize`

The maximum page size is 100.

## HTTP Status Codes

| Status Code | Description |
|---|---|
| 200 | Successful request |
| 201 | Resource created |
| 400 | Invalid request |
| 401 | Authentication required |
| 403 | Access forbidden |
| 404 | Resource not found |
| 409 | Business rule conflict |
| 500 | Internal server error |

## Unit Testing

The application uses xUnit and Moq for testing business logic.

Run all tests:

```powershell
dotnet test
```

Build the complete solution:

```powershell
dotnet build
```

Important scenarios to test include:

- Successful order placement.
- Insufficient product stock.
- Product not found.
- Invalid order quantities.
- Order cancellation.
- Stock restoration.
- Duplicate cancellation.
- Invalid order status transitions.
- Authorization and ownership checks.

## Design Patterns

### Repository Pattern
Separates data access logic from business logic.

### Unit of Work Pattern
Coordinates database operations and provides transaction management.

### Dependency Injection
Provides loosely coupled services and repositories.

### Layered Architecture
Separates presentation, business logic, and data access responsibilities.

## Assumptions and Future Improvements

- User registration is not included.
- Initial Admin and Customer accounts are seeded through configuration.
- SQL Server is used as the database.
- Product management is restricted to Admin users.
- Order history is accessible according to user role and ownership.

Possible future improvements:

- Refresh token implementation.
- Product search and filtering.
- Structured audit logging.
- Optimistic concurrency handling.
- Integration tests using a dedicated test database.
- Docker support.
- CI/CD pipeline.

## Author

**Rashi Sharma**

Backend Developer – .NET / ASP.NET Core

**Project:** Order Management API  
**Purpose:** Bizgurukul Backend Developer (.NET) Technical Assignment
