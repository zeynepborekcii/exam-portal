# EduExamPortal

EduExamPortal is a role-based exam management portal built with ASP.NET Core and Angular.

## Features

- JWT authentication
- Manager, Teacher, and Student roles
- Manager dashboards and user/course management
- Course assignment management
- Teacher question bank
- Easy, Medium, and Hard question difficulty levels
- Exam generation from the question pool
- Exam publishing and unpublishing
- Student exam taking flow
- Answer save and exam submit actions
- Automatic result calculation
- Student, Teacher, and Manager result screens
- Exam PDF download

## Tech Stack

- Backend: ASP.NET Core, Entity Framework Core, SQL Server LocalDB
- Frontend: Angular, PrimeNG
- Database migrations: EF Core migrations

## Test Users

| Role | Email | Password |
| --- | --- | --- |
| Manager | `manager@eduexam.local` | `Manager123*` |
| Teacher | `teacher@eduexam.local` | `Teacher123*` |
| Student | `student@eduexam.local` | `Student123*` |

## URLs

- Backend URL: `http://localhost:5243`
- Swagger URL: `http://localhost:5243/swagger`
- Frontend URL: `http://127.0.0.1:4200/login`

## Backend Setup

```powershell
cd "C:\Users\Zzz\Desktop\EduExamPortal"
dotnet restore
dotnet ef database update --project src\EduExamPortal.Infrastructure --startup-project src\EduExamPortal.API
dotnet run --project src\EduExamPortal.API --launch-profile http
```

## Frontend Setup

```powershell
cd "C:\Users\Zzz\Desktop\EduExamPortal\frontend\edu-exam-portal-ui"
npm install
npm start
```

## Build

```powershell
cd "C:\Users\Zzz\Desktop\EduExamPortal"
dotnet build EduExamPortal.sln --no-restore

cd "C:\Users\Zzz\Desktop\EduExamPortal\frontend\edu-exam-portal-ui"
npm run build
```

## Migrations

Add a migration:

```powershell
dotnet ef migrations add MigrationName --project src\EduExamPortal.Infrastructure --startup-project src\EduExamPortal.API --output-dir Persistence\Migrations
```

Apply migrations:

```powershell
dotnet ef database update --project src\EduExamPortal.Infrastructure --startup-project src\EduExamPortal.API
```

## Configuration

Public `appsettings.json` values are safe placeholders. Keep real local secrets in user-secrets or ignored environment-specific settings files such as `appsettings.Development.json`.

Example JWT secret setup:

```powershell
dotnet user-secrets set "Jwt:Secret" "YOUR_LOCAL_DEVELOPMENT_SECRET" --project src\EduExamPortal.API
```

Do not commit real Gmail App Passwords, JWT production secrets, certificates, private keys, `node_modules`, `bin`, `obj`, or build output folders.
