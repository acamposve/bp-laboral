using Aspire.Hosting;

using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

bool usePostgres = builder.Configuration.GetValue("Aspire:UsePostgres", false);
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
    // under that name instead of the resource-derived one. Enabling this path stays opt-in via
    // `Aspire:UsePostgres`, unchanged from the T0-05 baseline.
    web.WithEnvironment("ConnectionStrings__Default", database)
        .WaitFor(database);
}

builder.Build().Run();