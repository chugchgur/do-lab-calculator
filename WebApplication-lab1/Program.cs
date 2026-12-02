using Microsoft.EntityFrameworkCore;
using WebApplication_lab1.Data;
using WebApplication_lab1.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Подключение к MariaDB.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<CalculatorDbContext>(options =>
    options.UseMySql(connectionString, new MariaDbServerVersion(new Version(10, 5)),
        mysql => mysql.EnableRetryOnFailure()));

var app = builder.Build();

// Применяем миграции при старте: создаёт БД и таблицы, если их нет.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CalculatorDbContext>();
    db.Database.Migrate();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Calculator}/{action=Index}/{id?}");

app.Run();
