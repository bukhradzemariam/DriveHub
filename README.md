# DriveHub

A C#/.NET 10 educational console application for managing a car rental system.

## Features
- Customer registration, email verification and role-based menus
- Cars, categories, features and branches
- Reservations and status management
- Payment records, favorites and reviews
- Reports and statistics
- SQL Server persistence with Entity Framework Core and migrations

## Tech stack
C#, .NET 10, Entity Framework Core, SQL Server, BCrypt.

## Project structure
- `Domain/`: entities and enums
- `Data/`: EF Core context and entity configuration
- `Services/`: application logic
- `UI/`: console menus
- `Migrations/`: EF Core migration history

## Local setup
1. Install the .NET 10 SDK and SQL Server (or SQL Server Express/LocalDB on Windows).
2. Open `DriveHub.slnx` in Visual Studio, or enter the `DriveHub` project folder in a terminal.
3. In `DriveHub/Data/Database.cs`, configure the SQL Server connection for your own local instance. The repository uses a generic LocalDB example; do not commit personal server names or credentials.
4. If testing email-dependent features or initial admin setup, configure the following .NET User Secrets for the project: `Smtp:Email`, `Smtp:Password` and `MainAdmin:Password`. Set the main admin email in `Services/MainAdminService.cs` to a test address you control.
5. Restore the project, apply EF Core migrations to a new local test database, and run the console application.
   - `dotnet restore`
   - `dotnet ef database update` (requires a compatible dotnet-ef tool)
   - `dotnet run`

This is coursework, not a commercial deployment. Use fictional records in a test database. SMTP features can send actual email when configured, so use test settings and addresses you control. Payment management is represented as application records; there is no claim of a live payment gateway.

## Author
Mariam Bukhradze
