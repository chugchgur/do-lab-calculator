using Microsoft.EntityFrameworkCore;
using WebApplication_lab1.Models;

namespace WebApplication_lab1.Data
{
    public class CalculatorDbContext : DbContext
    {
        public CalculatorDbContext(DbContextOptions<CalculatorDbContext> options)
            : base(options)
        {
        }

        public DbSet<DataInputVariant> DataInputVariants => Set<DataInputVariant>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DataInputVariant>(entity =>
            {
                entity.ToTable("DataInputVariants");
                entity.HasKey(x => x.ID_DataInputVariant);
            });
        }
    }
}
