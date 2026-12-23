# Task Management System

Cohort 10 — .NET Fullstack (.NET + ReactJS) assignment for **Salman Fayyaz**.

A web-based task management system where users log in to organise, assign, prioritise and track tasks. Admins create users, assign tasks to anyone and see every task; regular users see and manage only their own.

![Dashboard](docs/screenshots/dashboard.png)

## Tech Stack

| Area | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10) |
| Data access | Entity Framework Core 10 + SQL Server |
| Auth | ASP.NET Core Identity + JWT (roles: Admin, User) |
| Logging | Serilog (console + daily rolling log files) |
| Error handling | Global exception handler returning ProblemDetails |
| Testing | xUnit + Moq + EF Core In-Memory |
| Frontend | React 19 (Vite) + React Router |
| Code quality | SonarQube, ESLint, CodeRabbit |
| Version control | Git (GitHub, fork + pull requests) |

## Features

- [x] Sign up, log in (JWT) and log out
- [x] Roles: **Admin** and **User**; first Admin account seeded on startup
- [x] Admin creates users (Admin or User)
- [x] Task CRUD with title, description, status, priority, category, due date and assignee
- [x] Admin assigns tasks to any user; users create tasks for themselves
- [x] Task list with filters (status, priority, category, assignee) and text search
- [x] Dashboard with Total / Pending / In Progress / Completed / Overdue counts
- [x] Categories (seeded: Work, Personal, Study, Other; Admin can add more)
- [x] User profile page
- [x] Application logging with Serilog (logins, user creation, task changes, errors)
- [x] Global exception handling with clean error messages
- [x] Unit tests for services, controllers and middleware
- [x] SonarQube analysis (C# and JavaScript)
- [ ] Optional: SignalR real-time updates
- [ ] Optional: export/import tasks

### Who can do what

| Action | Admin | User |
|---|---|---|
| See tasks | All tasks | Tasks assigned to them or created by them |
| Create a task | For any active user | For themselves only |
| Edit a task | Any task | Tasks assigned to them or created by them (cannot reassign) |
| Delete a task | Any task | Only tasks they created |
| Dashboard counts | All tasks | Their own tasks |
| Create users / categories | Yes | No |

A user who opens someone else's task gets **404 Not Found**, so they cannot tell whether it exists.

## Screenshots

| Login | Task list |
|---|---|
| ![Login](docs/screenshots/login.png) | ![Task list](docs/screenshots/task-list.png) |

| Task detail | New / edit task |
|---|---|
| ![Task detail](docs/screenshots/task-detail.png) | ![Task form](docs/screenshots/task-form.png) |

| Admin: create user | SonarQube |
|---|---|
| ![Create user](docs/screenshots/create-user.png) | ![SonarQube](docs/screenshots/sonarqube.png) |

## Project Structure

```
cohort-10-dotnet-17226-salman/
├── Backend/
│   ├── TaskManager.slnx
│   ├── Api/
│   │   ├── Controllers/       # Auth, Users, Tasks, Categories, Dashboard, Health
│   │   ├── Data/
│   │   │   ├── Configurations/   # EF Core table settings + seed categories
│   │   │   ├── Migrations/
│   │   │   ├── AppDBContext.cs
│   │   │   └── DbSeeder.cs       # Roles + first Admin
│   │   ├── DTOs/              # Request/response models (Auth, Tasks, Categories, Dashboard, Users)
│   │   ├── Enums/             # UserRole, TaskItemStatus, TaskPriority
│   │   ├── Extensions/        # JWT setup, reading the current user from the token
│   │   ├── Middleware/        # Global exception handler + custom exceptions
│   │   ├── Models/            # AppUser, TaskItem, Category
│   │   ├── Services/          # Business logic and permission rules
│   │   └── Program.cs
│   └── Api.Tests/             # xUnit tests (Controllers, Services, Middleware)
└── frontend/
    └── src/
        ├── api/               # fetch wrapper + error messages
        ├── auth/              # login state (token, user, roles)
        ├── components/        # Layout, protected routes, task form, badges
        ├── hooks/             # useApiData (loading data for pages)
        ├── pages/             # Login, Register, Dashboard, Tasks, Task detail, Task form, Profile, Create user
        └── utils/             # date helpers
```

## Getting Started

> Run each command block from the **repository root** (the folder that contains `Backend/` and `frontend/`) unless it says otherwise.

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js (LTS)](https://nodejs.org/)
- SQL Server (LocalDB, Express or Developer edition) + SSMS
- EF Core CLI: `dotnet tool install --global dotnet-ef`
- Git

### 1. Clone

```bash
git clone https://github.com/Salmanfayyaz123/cohort-10-dotnet-17226-salman.git
cd cohort-10-dotnet-17226-salman
```

### 2. Configure local secrets

Secrets are **not** stored in `appsettings.json`. Set them with .NET user-secrets (stored on your machine only):

```bash
cd Backend/Api

# SQL Server connection (use your own server name)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=TasksManagerDB;Trusted_Connection=True;TrustServerCertificate=True"

# Password for the seeded Admin account
# (min 8 chars, with uppercase, lowercase, number and symbol)
dotnet user-secrets set "SeedAdmin:Password" "YOUR_ADMIN_PASSWORD"

# JWT signing key (random, at least 32 characters)
dotnet user-secrets set "Jwt:Key" "YOUR_LONG_RANDOM_SECRET_KEY"

cd ../..
```

Check them with `dotnet user-secrets list --project Backend/Api/Api.csproj`.

The seeded Admin's name and email are in `appsettings.json` under `SeedAdmin` (default email: `admin@taskmanager.com`).

### 3. Run the backend

```bash
cd Backend/Api
dotnet run
```

On startup the API applies the database migrations, then creates the roles, the Admin account and the default categories. It listens on `http://localhost:5072`.

### 4. Run the frontend

In a second terminal:

```bash
cd frontend
npm install
npm run dev
```

Open http://localhost:5173 and log in as the Admin.

The API address comes from `frontend/.env.development` (`VITE_API_URL`). The API allows requests from the origins listed under `Cors:AllowedOrigins` in `appsettings.json`.

### 5. Run the tests

```bash
cd Backend
dotnet test
```

Service tests use the EF Core in-memory database, so they need no SQL Server.

## API Endpoints

All endpoints except health, login and register need an `Authorization: Bearer <token>` header.

| Method | Endpoint | Who | Description |
|---|---|---|---|
| GET | `/api/health` | anyone | Health check |
| POST | `/api/auth/register` | anyone | Sign up (always creates a User) |
| POST | `/api/auth/login` | anyone | Log in, returns a JWT |
| GET | `/api/auth/me` | logged in | User info from the token |
| GET | `/api/users/me` | logged in | Own profile from the database |
| GET | `/api/users` | Admin | Active users (for assigning tasks) |
| POST | `/api/users` | Admin | Create an Admin or User |
| GET | `/api/tasks` | logged in | Task list. Filters: `status`, `priority`, `categoryId`, `search`, `assignedToUserId` (Admin) |
| GET | `/api/tasks/{id}` | logged in | One task |
| POST | `/api/tasks` | logged in | Create a task |
| PUT | `/api/tasks/{id}` | logged in | Update a task |
| DELETE | `/api/tasks/{id}` | logged in | Delete a task |
| GET | `/api/categories` | logged in | All categories |
| POST | `/api/categories` | Admin | Add a category |
| GET | `/api/dashboard/counts` | logged in | Task counts by status, plus overdue |

Errors are returned as [ProblemDetails](https://datatracker.ietf.org/doc/html/rfc9457) JSON: 400 (invalid data), 401 (not logged in), 403 (not allowed), 404 (not found), 409 (duplicate), 500 (unexpected; details hidden outside Development).

## Code Quality

### ESLint

```bash
cd frontend
npm run lint
```

### SonarQube

Requires a running SonarQube server (`http://localhost:9000`), a project with key `Cohort_10_Task_Manager`, an analysis token in the `SONAR_TOKEN` environment variable, and the tools `dotnet tool install --global dotnet-sonarscanner` and `dotnet tool install --global dotnet-coverage`.

From the repository root (PowerShell):

```powershell
dotnet sonarscanner begin /k:"Cohort_10_Task_Manager" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="$env:SONAR_TOKEN" /d:sonar.projectBaseDir="$PWD" /d:sonar.cs.vscoveragexml.reportsPaths="coverage.xml" /d:sonar.exclusions="**/node_modules/**,**/dist/**,**/Migrations/**" /d:sonar.coverage.exclusions="**/Program.cs,frontend/**"
dotnet build Backend/TaskManager.slnx --no-incremental
dotnet-coverage collect "dotnet test Backend/TaskManager.slnx --no-build" -f xml -o "coverage.xml"
dotnet sonarscanner end /d:sonar.token="$env:SONAR_TOKEN"
```

This analyses both the C# backend and the React frontend. Coverage is measured for the backend only.

### CodeRabbit

Every pull request is reviewed automatically using `.coderabbit.yaml` (missing null checks and synchronous I/O in async code are flagged as high priority).

## Git Workflow

The main repository only accepts changes through pull requests, so work happens in a fork:

- `origin`: my fork (`Salmanfayyaz123/cohort-10-dotnet-17226-salman`), where branches are pushed
- `upstream`: the cohort repository, where pull requests are opened into `main`

```bash
git checkout main
git pull upstream main
git checkout -b feature/<name>
# ...commit...
git push -u origin feature/<name>
# then open a pull request on GitHub into upstream main
```

Commit messages follow: `feat:`, `fix:`, `chore:`, `test:`, `docs:`, `refactor:`.

## Known Limitations

- The JWT is kept in the browser's `localStorage` so a page refresh keeps you logged in. Any script running on the page could read it; a production app would use a secure, HTTP-only cookie instead.
- Unit tests use the EF Core in-memory database, which does not enforce SQL Server rules such as unique indexes and foreign keys. Those behaviours were checked manually with Postman.
- "Today" for overdue tasks and due-date checks is the UTC date, so it changes at midnight UTC rather than at the user's local midnight.
- There is no pagination on the task list yet.
- The optional SignalR real-time updates and export/import features are not implemented.