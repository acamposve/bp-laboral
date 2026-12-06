using Aspire.Hosting;

using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL is part of the default local composition (T0-05b). The application under
// development is database-backed, and a composition that silently omits the database makes the
// readiness endpoint meaningless. Set `Aspire__UsePostgres=false` (environment variable) or edit
// `appsettings.json` to run the web application alone; the environment/secret matrix still governs
// every real environment (docs/migration/ENVIRONMENT_MATRIX.md).
bool usePostgres = builder.Configuration.GetValue("Aspire:UsePostgres", true);
var web = builder.AddDotnetProject(
    "web",
    "../Bplaboral.Web/Bplaboral.Web.csproj",
    options => options.LaunchProfileName = "http");

if (usePostgres)
{
    var postgres = builder.AddPostgres("postgres");
    var database = postgres.AddDatabase("bplaboral");

    // The web application reads the documented key `ConnectionStrings:Default`
    // (docs/migration/ENVIRONMENT_MATRIX.md §3), so the Aspire connection string is injected
    // under that name instead of the resource-derived one. Readiness reports the database as a
    // mandatory dependency once this path is active (T0-05b).
    web.WithEnvironment("ConnectionStrings__Default", database)
        .WaitFor(database);
}

builder.Build().Run();