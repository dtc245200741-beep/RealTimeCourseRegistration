
using Audit.Service.Models;
using Microsoft.EntityFrameworkCore;

namespace Audit.Service.Data;

public class AuditDbContext(
    DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.EventType)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.RegistrationId);
            entity.HasIndex(x => x.OccurredAt);
        });
    }
}
