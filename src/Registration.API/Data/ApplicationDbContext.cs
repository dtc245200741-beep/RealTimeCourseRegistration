
using Microsoft.EntityFrameworkCore;
using Registration.API.Models;

namespace Registration.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();

    public DbSet<CourseRegistration> CourseRegistrations
        => Set<CourseRegistration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Chỉ ngăn đăng ký trùng khi trạng thái là Registered.
        // Cho phép đăng ký lại nếu bản ghi cũ đã Cancelled.
        modelBuilder.Entity<CourseRegistration>()
            .HasIndex(r => new { r.StudentId, r.CourseSectionId })
            .IsUnique()
            .HasFilter("\"Status\" = 1");
    }
}
