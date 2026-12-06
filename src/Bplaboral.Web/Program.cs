using Bplaboral.ServiceDefaults;
using Bplaboral.Web.Configuration;
using Bplaboral.Web.Routing;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddControllersWithViews();

// PostgreSQL persistence baseline (T0-06a). Registers the DbContext only when
// ConnectionStrings:Default is supplied externally; otherwise the app runs without a database.
builder.Services.AddBplaboralPersistence(builder.Configuration);
builder.Services.AddBplaboralRuntimeValidation(builder.Configuration, builder.Environment);

var app = builder.Build();
app.UseCanonicalHost();
app.UseW3CTraceContext();
app.UseCorrelationId();
app.UseLegacyRoutes();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapDefaultEndpoints();


app.Run();

public partial class Program
{
}