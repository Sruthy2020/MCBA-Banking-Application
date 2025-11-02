using MCBA.Infrastructure;
using MCBA.Web.Services;
using MCBA.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

//pull in shared appsettings from solution root (useful when running from subproject)...
var solutionRoot = Directory.GetParent(builder.Environment.ContentRootPath)!.FullName;
builder.Configuration
    .AddJsonFile(Path.Combine(solutionRoot, "appsettings.json"), optional: true, reloadOnChange: true)
    .AddJsonFile(Path.Combine(solutionRoot, $"appsettings.{builder.Environment.EnvironmentName}.json"),
                 optional: true, reloadOnChange: true);

//helper to resolve the connection string from multiple possible keys...
string? ResolveConn(IConfiguration c)
    => c.GetConnectionString("McbaDb")
    ?? c["ConnectionStrings:McbaDb"];

var connStr = ResolveConn(builder.Configuration);

//simple diagnostics to help during setup...
Console.WriteLine($"[Config] ENV={builder.Environment.EnvironmentName}");
Console.WriteLine($"[Config] Connection string present? {!string.IsNullOrWhiteSpace(connStr)}");

//mvc + razor...
builder.Services.AddControllersWithViews();

//session setup (in-memory for demo)...
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opt =>
{
    opt.Cookie.Name = ".MCBA.Web.Session";
    opt.IdleTimeout = TimeSpan.FromMinutes(30);
    opt.Cookie.HttpOnly = true;
    opt.Cookie.IsEssential = true;
});

//dbcontext wired to sql server...
builder.Services.AddDbContext<MCBADbContext>(opt =>
{
    if (string.IsNullOrWhiteSpace(connStr))
        throw new InvalidOperationException("No DB connection string found in configuration.");
    opt.UseSqlServer(connStr);
});

//app services + http client + seeding + background scheduler...
builder.Services.AddBusinessServices();
builder.Services.AddHttpClient();
builder.Services.AddScoped<SeedingEfService>();
builder.Services.AddHostedService<BillPayScheduler>();

var app = builder.Build();

//apply pending migrations on startup (safe for demo/dev; be careful in prod)...
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MCBADbContext>();
    await db.Database.MigrateAsync();
}

//seed demo data if tables are empty...
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedingEfService>();
    await seeder.SeedIfEmptyAsync();
}

//prod-ish error handling + hsts (dev uses developer exception page by default)...
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

//standard middleware chain...
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

//root url: bounce to login...
app.MapGet("/", () => Results.Redirect("/Auth/Login"));

//default conventional route...
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

//run the app...
app.Run();
