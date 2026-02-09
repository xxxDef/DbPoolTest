using System;
using DbPoolTest.Models;
using Microsoft.EntityFrameworkCore;

namespace DbPoolTest.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Record> Records { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Record>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Data).HasMaxLength(500);
            });
        }
    }
}
