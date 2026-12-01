using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace WebApplication_lab1.Data
{
    public class CalculatorDbContextFactory : IDesignTimeDbContextFactory<CalculatorDbContext>
    {
        public CalculatorDbContext CreateDbContext(string[] args)
        {
            var basePath = FindProjectDirectory();

            var config = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Строка подключения 'DefaultConnection' не найдена в appsettings.json.");

            var options = new DbContextOptionsBuilder<CalculatorDbContext>()
                .UseMySql(connectionString, new MariaDbServerVersion(new Version(10, 5)))
                .Options;

            return new CalculatorDbContext(options);
        }

        private static string FindProjectDirectory()
        {
            var candidates = new[]
            {
                Directory.GetCurrentDirectory(),
                Path.Combine(Directory.GetCurrentDirectory(), "WebApplication-lab1"),
                AppContext.BaseDirectory
            };

            foreach (var dir in candidates)
            {
                if (File.Exists(Path.Combine(dir, "appsettings.json")))
                {
                    return dir;
                }
            }

            throw new FileNotFoundException("Не найден appsettings.json для design-time.");
        }
    }
}
