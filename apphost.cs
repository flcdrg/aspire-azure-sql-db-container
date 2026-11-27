#:package Aspire.Hosting.AppHost@17.0.0
#:package Aspire.Hosting.Azure.Sql@17.0.0
#:package Aspire.Hosting.Dotnet@17.0.0

var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddAzureSqlServer("sql")
    .RunAsContainer(container => container
        .WithImageRegistry("mcr.microsoft.com")
        .WithImage("mssql/azure-sql-db-server", "latest"));

var database = sql.AddDatabase("appdb");

builder.AddDotnetProject("demo", "demo.cs")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();