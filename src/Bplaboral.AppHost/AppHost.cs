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
    web.WithReference(database).WaitFor(database);
}

builder.Build().Run();