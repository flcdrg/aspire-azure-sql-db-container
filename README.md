# aspire-azure-sql-db-container

A file-based Aspire AppHost and a single-file .NET 11 / EF Core 11 console demo
using the [Azure SQL Database container](https://microsoft.github.io/azure-sql-dev-hub/).

```text
sql (Azure SQL Database container locally)
  -> appdb (database provisioned by Aspire)
    -> demo (creates, seeds, and queries TodoItems, then exits)
```

## Prerequisites

- .NET 11 SDK and Aspire CLI 17.
- Docker with its engine running and enough memory for the database (at least 2 GB).
- Internet access for the initial NuGet restore and image pull.

The public-preview image is
`mcr.microsoft.com/mssql/azure-sql-db-server:latest`. It supports Linux ARM64 and
AMD64, including native ARM64 on Apple silicon through Docker. No private-registry
sign-up or Azure account is needed for this local demo.

`RunAsContainer()` defaults to the **SQL Server** image. `apphost.cs` explicitly
overrides that image to run the **Azure SQL Database** engine instead, while
retaining `AddAzureSqlServer` / `AddDatabase` as the Azure resource model.
The dashboard still labels the underlying resources as SQL Server resources;
the demo verifies the actual engine identity.

## Run

From the repository root:

```sh
aspire start --apphost apphost.cs
aspire wait appdb --apphost apphost.cs
aspire wait demo --status down --apphost apphost.cs
aspire logs demo --apphost apphost.cs
```

Open the dashboard URL printed by `aspire start` to inspect the resources and
console logs. The demo waits for `appdb`, then prints:

```text
EngineEdition = 5; Edition = SQL Azure
Queried 3 todo items:
1: Run Azure SQL Database locally (complete: True)
2: Create a table with EF Core (complete: True)
3: Query the sample data (complete: False)
```

The demo's successful final state is **Finished**: it is a one-shot console app,
not a web service. Rerun it without recreating the database:

```sh
aspire resource demo start --apphost apphost.cs
aspire wait demo --status down --apphost apphost.cs
aspire logs demo --apphost apphost.cs --tail 8
```

Seeding only occurs when the table is empty, so rerunning the demo does not
duplicate the sample rows. Stop the AppHost when done:

```sh
aspire stop --apphost apphost.cs
```

The database container has session lifetime and no volume or bind mount.
Its data is disposable: a fresh AppHost session creates a new database and table.

## Implementation notes

Aspire provisions `appdb` and supplies SQL authentication credentials, a dynamic
host port, and the local self-signed certificate trust setting via
`ConnectionStrings__appdb`. `demo.cs` reads this injected value; no credentials
or connection strings are committed. Run the demo through Aspire, not directly.

EF Core uses the SQL Server provider (which also supports Azure SQL Database),
transient-failure retries, and `EnsureCreatedAsync` to create the demo schema.
`EnsureCreated` is not a schema-upgrade strategy; use migrations for an evolving
application. Native AOT is disabled for the file-based demo because this EF Core
model/schema initialization uses runtime reflection.

The preview's `latest` tag can change. Refresh the cached image explicitly:

```sh
docker pull mcr.microsoft.com/mssql/azure-sql-db-server:latest
```

With dependencies and the image already cached, local runs can work offline.
For reproducible builds, pin a tested image digest instead of `latest`.

Azure deployment is not implemented or validated here. Retaining the Azure
resource model does not configure application compute, cloud identity and
permissions, or production schema management. Local SQL authentication and
certificate trust are development settings, not production guidance.

## Build and formatting checks

```sh
dotnet build apphost.cs
dotnet build demo.cs
dotnet format apphost.cs --verify-no-changes --no-restore
dotnet format demo.cs --verify-no-changes --no-restore
```
