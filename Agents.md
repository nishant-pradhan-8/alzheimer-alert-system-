# ASP.NET Core MVC – Alzheimer’s Missing Person Alert System

## Project overview
Build an Alzheimer’s Missing Person Alert System using ASP.NET Core MVC.

The application has four user-facing roles:
1. Caregiver
2. Volunteer
3. Authority
4. Public (anonymous access)

## Architecture
- Use ASP.NET Core MVC.
- Use mysql as database.
- Use Entity Framework Core.
- Use ASP.NET Core Identity for authentication and authorization.
- Use dependency injection.
- Keep business logic outside controllers.
- Use interfaces for external services and business service boundaries.
- Use ViewModels instead of exposing EF entities directly to views.

## Coding standards
- Follow SOLID principles where practical.
- Use asynchronous methods for database and I/O operations.
- Use meaningful class, method, and variable names.
- Keep controllers thin.
- Use Data Annotations and server-side validation.
- Handle exceptions appropriately.
- Avoid unnecessary abstractions and duplicated code.
- Do not generate unnecessary files.

## Authorization
- Caregiver, Volunteer, and Authority areas must have role-based authorization.
- Public pages must allow anonymous access.
- Never allow users to register themselves as Authority.
- Only authorized Authority users can approve missing-person reports and verify sightings.
- Never trust role IDs or user IDs submitted by the client.

## Database
- Use Entity Framework Core migrations.
- Keep entity configurations organized.
- Use enums for workflow statuses.
- Define relationships and delete behaviors explicitly.
- Do not store secrets in source control.

## Privacy and security
- Never expose medical notes or private caregiver information publicly.
- Validate uploaded file type, size, and content.
- Prevent unauthorized access to patient and case records.
- Use anti-forgery protection for state-changing forms.
- Apply server-side authorization to every sensitive operation.


## MVC Architecture Rules

### Controller Rules
- Every controller action that receives form data must be a `[HttpPost]` method
- Every `[HttpPost]` action must check `ModelState.IsValid` before processing
- Never put database code directly in a controller
- Use `TempData["SuccessMessage"]` and `TempData["ErrorMessage"]` for flash messages
- Always `return RedirectToAction(...)` after a successful POST (PRG pattern — Post/Redirect/Get)
- Use `return View(viewModel)` to re-display form with errors when `ModelState.IsValid` is false

### ViewModel Rules
- Every view must have a corresponding strongly-typed ViewModel
- Never use `ViewBag` or `ViewData` as the primary data carrier — use ViewModels
- `ViewBag` is only acceptable for small supplementary data (e.g. dropdown lists, `returnUrl`)
- ViewModels live in `ViewModels/` — entities live in `Models/`
- ViewModels use Data Annotations for validation


## Project Structure Standards

The project must follow this structure:

```
Controllers/
Services/
Repositories/
Data/
Helpers/
Models/
ViewModels/
Views/
wwwroot/
Migrations/
```

### Layer Responsibilities

#### Controllers

Controllers handle HTTP requests and responses only.

Controllers must:

* Validate ModelState
* Call Services
* Return Views or Redirects
* Set TempData messages

Controllers must NOT:

* Contain business logic
* Access Entity Framework DbContext directly
* Execute SQL queries

#### Services

Services contain business logic and application workflows.

Each service is a pair of files: `IServiceName.cs` + `ServiceName.cs`.

Keep services simple — avoid extra abstraction layers. Co-locate small result types (e.g. `AuthResult`) in the same file as the interface **only when** a method must return multiple related values (success, message, data). Do not create separate result/response files unless the type is shared across multiple services.

Services may:
* Validate business rules
* Coordinate multiple repositories
* Handle checkout logic
* Handle order status transitions

Services must NOT:
* Render views
* Contain UI-specific logic

#### Repositories

Repositories contain data-access logic only.

Each repository is a pair of files: `IRepositoryName.cs` + `RepositoryName.cs`.

Examples:

* UserRepository
* ProductRepository
* OrderRepository

Repositories may:

* Query Entity Framework
* Perform CRUD operations
* Return entities

Repositories must NOT:

* Contain business rules
* Perform authorization checks
* Manage UI concerns

#### Data

Contains:

* `OnlineStoreDbContext`
* Entity Framework configurations
* Database initialization and seed logic (`DbInitializer`)

### Entity and ViewModel Separation

Entities live in `Models/`:

ViewModels live in `ViewModels/`:
