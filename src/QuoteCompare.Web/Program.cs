using Microsoft.EntityFrameworkCore;
using QuoteCompare.Core;
using QuoteCompare.Data;

var builder = WebApplication.CreateBuilder(args);
var storageDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
var connectionString = builder.Configuration.GetConnectionString("Quotes");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Directory.CreateDirectory(storageDirectory);
    connectionString = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(storageDirectory, "quotes.db")
    }.ToString();
}

builder.Services.AddDbContext<ComparisonDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IComparisonStore, ComparisonStore>();
builder.Services.AddControllersWithViews();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await ComparisonDatabase.InitializeAsync(scope.ServiceProvider.GetRequiredService<ComparisonDbContext>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Comparisons}/{action=Index}/{id?}");
await app.RunAsync();
