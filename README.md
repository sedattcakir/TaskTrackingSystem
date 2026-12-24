# Task Tracking System

[![CI](https://github.com/sedattcakir/TaskTrackingSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/sedattcakir/TaskTrackingSystem/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Express%20or%20later-CC2927)

A role-based web app where teams manage their projects and tasks in one place. Admins organise projects, users and tasks; staff see only the tasks assigned to them and update their status.

Built with ASP.NET Core, Entity Framework Core and SQL Server. The user interface is in Turkish.

![A tour of the tasks, projects, users and activity log screens](docs/images/overview.gif)

**Contents:** [Features](#features) · [Screens](#screens) · [Tech stack](#tech-stack) · [Getting started](#getting-started) · [Configuration](#configuration) · [Architecture](#architecture) · [Security](#security) · [API](#api) · [Tests](#tests)

## Features

- Tasks grouped by project, with priority, start and due dates, and multiple assignees
- **Pending → In progress → Completed** workflow, with overdue tasks highlighted
- User management with profile pictures
- Password reset by email
- Activity log of sign-in attempts and password changes

| Permission | Admin | Staff |
|---|:---:|:---:|
| View tasks | All | Assigned to them |
| Create, edit and delete tasks | ✅ | – |
| Update task status | ✅ | Assigned to them, forward only |
| View projects | ✅ | ✅ |
| Create and delete projects | ✅ | – |
| Manage users | ✅ | – |
| View the activity log | ✅ | – |

## Screens

**An admin creates a task and assigns it to two people**

![An admin fills in the new task form and the task appears in the list](docs/images/create-task.gif)

**A staff member moves the task to "In progress"**

![A staff member opens a task and changes its status](docs/images/update-status.gif)

## Tech stack

| Layer | Technologies |
|---|---|
| Backend | C#, .NET 10, ASP.NET Core MVC with a JSON API |
| Data | Entity Framework Core 10, SQL Server |
| Frontend | Razor, JavaScript, Bootstrap 5 |
| Security | Cookie authentication, BCrypt, reCAPTCHA, ASP.NET Core rate limiting |
| Email | MailKit |
| Testing and CI | xUnit, GitHub Actions |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) or any other SQL Server edition
- [Git](https://git-scm.com/downloads)

### Installation

1. **Clone the repository and restore the packages and tools**

   ```bash
   git clone https://github.com/sedattcakir/TaskTrackingSystem.git
   cd TaskTrackingSystem
   dotnet restore
   dotnet tool restore
   ```

2. **Set the first admin account**

   Choose your own email and a strong password. They are saved in the user secrets store on your computer, not in the project.

   ```bash
   dotnet user-secrets set "AdminSettings:Email" "admin@example.com" --project TaskTrackingSystem
   dotnet user-secrets set "AdminSettings:Password" "<a strong password>" --project TaskTrackingSystem
   ```

3. **Set the connection string (only if needed)**

   The app connects to `.\SQLEXPRESS` with Windows authentication by default. Skip this step if that matches your setup.

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>" --project TaskTrackingSystem
   ```

4. **Create the database**

   ```bash
   dotnet ef database update --project TaskTrackingSystem
   ```

5. **Trust the local HTTPS certificate (first time only)**

   ```bash
   dotnet dev-certs https --trust
   ```

6. **Run the app**

   ```bash
   dotnet run --project TaskTrackingSystem --launch-profile https
   ```

Open `https://localhost:7250` and sign in with the admin account from step 2. You are asked to change the password on first sign-in.

### Troubleshooting

| Problem | Solution |
|---|---|
| `İlk admin oluşturulamadı` on startup | The first admin account is missing. Repeat step 2. |
| Cannot connect to SQL Server | Check that the SQL Server service is running and that the server name in step 3 is correct. |
| The browser warns about the certificate | Repeat step 5 and restart the browser. |

## Configuration

Use `dotnet user-secrets` during development and environment variables in production. In environment variables, replace `:` with `__`, for example `Smtp__Host`.

| Setting | Description | Default |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string | `TaskTrackingSystem` on `.\SQLEXPRESS` |
| `AdminSettings:Email`, `AdminSettings:Password` | First admin account; required while no admin exists | – |
| `App:BaseUrl` | Site address used in email links | `https://localhost:7250` in development |
| `Smtp:Host`, `Smtp:Port` | Mail server | –, `587` |
| `Smtp:UserName`, `Smtp:Password` | Mail account | – |
| `Smtp:FromAddress`, `Smtp:FromName` | Sender address and name | –, `Görev Takip Sistemi` |
| `Recaptcha:SiteKey`, `Recaptcha:SecretKey` | reCAPTCHA v2 keys | Google's test keys in development |

### Email (optional)

The app works without a mail server: in development, the password reset link is written to the console. To send real emails with Gmail:

```bash
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:UserName" "<your email>" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:Password" "<app password>" --project TaskTrackingSystem
dotnet user-secrets set "Smtp:FromAddress" "<your email>" --project TaskTrackingSystem
```

Gmail requires an [app password](https://support.google.com/accounts/answer/185833) instead of your normal password.

### reCAPTCHA

The [test keys](https://developers.google.com/recaptcha/docs/faq) used in development accept every request. Set your own keys in production.

## Architecture

```
TaskTrackingSystem/
  Controllers/   Pages, JSON API and account actions
  Data/          EF Core database context
  Migrations/    Database schema and seed data
  Models/        Entities and request models
  Services/      Email queue and delivery
  Views/         Razor pages
TaskTrackingSystem.Tests/   Unit tests
```

```mermaid
erDiagram
    Projects ||--o{ Tasks : "contains"
    Tasks ||--o{ TaskAssignments : "has"
    Users ||--o{ TaskAssignments : "receives"
    Projects {
        guid Id PK
        string Title
        string Description
    }
    Tasks {
        guid Id PK
        guid ProjectId FK
        string Title
        int StatusCode
        int Priority
        datetime StartDate
        datetime CompletionDate
    }
    TaskAssignments {
        int Id PK
        guid TaskId FK
        guid UserId FK
    }
    Users {
        guid Id PK
        string Name
        string Email
        string Role
    }
```

Emails are sent from a background queue instead of during the request. Pages stay fast when the mail server is slow, and response times do not reveal whether an address is registered.

## Security

- **Passwords:** hashed with BCrypt; the hash is never included in an API response.
- **Sign-in:** an account is locked for 120 minutes after 5 failed attempts. Sign-in is also protected by rate limiting and reCAPTCHA.
- **Sessions:** cookies are `HttpOnly`, `Secure` and `SameSite=Strict`. A session ends when the user's role changes or the user is deleted.
- **Password reset:** links expire after 1 hour and work once. Only a hash of the token is stored.
- **CSRF:** the API validates a token on every request that changes data.
- **Secrets:** passwords and production keys are kept out of the code.

## API

All endpoints require a signed-in user.

| Method | Endpoint | Access |
|---|---|---|
| GET | `/api/me` | Everyone |
| GET | `/api/tasks`, `/api/tasks/{id}` | Everyone; staff see only their own tasks |
| POST | `/api/tasks` | Admin |
| PUT | `/api/tasks/{id}` | Admin; staff can change only the status |
| PUT | `/api/tasks/{id}/assignments` | Admin |
| DELETE | `/api/tasks/{id}` | Admin |
| GET | `/api/projects`, `/api/statuses`, `/api/priorities` | Everyone |
| POST, DELETE | `/api/projects`, `/api/projects/{id}` | Admin |
| GET, POST, DELETE | `/api/users`, `/api/users/{id}` | Admin |
| GET | `/api/auditlogs` | Admin |

## Tests

```bash
dotnet test
```

The tests cover task rules, role permissions, password rules and password reset. On every pull request, GitHub Actions also applies the migrations to a real SQL Server and checks that the app starts.

## Related project

[TaskTrackingMobile](https://github.com/sedattcakir/TaskTrackingMobile): the mobile version of this system, built with React Native and Firebase.

## Author

**Sedat Enes Çakır** · [Portfolio](https://sedattcakir.github.io) · [LinkedIn](https://www.linkedin.com/in/sedatenescakir) · [GitHub](https://github.com/sedattcakir)
