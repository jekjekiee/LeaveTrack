using LeaveManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<OvertimeRequest> OvertimeRequests => Set<OvertimeRequest>();
    public DbSet<UndertimeRequest> UndertimeRequests => Set<UndertimeRequest>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>()
            .HasIndex(d => d.Code).IsUnique();

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasIndex(e => e.EmployeeCode).IsUnique();
            entity.HasIndex(e => e.Username).IsUnique();

            entity.HasOne(e => e.Department)
                  .WithMany(d => d.Employees)
                  .HasForeignKey(e => e.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaveType>()
            .HasIndex(t => t.Name).IsUnique();

        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.HasIndex(b => new { b.EmployeeId, b.LeaveTypeId, b.Year }).IsUnique();
            entity.Property(b => b.Entitlement).HasPrecision(6, 1);
            entity.Property(b => b.Used).HasPrecision(6, 1);

            entity.HasOne(b => b.Employee)
                  .WithMany(e => e.LeaveBalances)
                  .HasForeignKey(b => b.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.LeaveType)
                  .WithMany()
                  .HasForeignKey(b => b.LeaveTypeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Enum values are persisted as readable strings ("Pending", "Approved"...)
        // which keeps the MySQL data easy to inspect during the demo.
        modelBuilder.Entity<Employee>().Property(e => e.Role).HasConversion<string>().HasMaxLength(20);
        modelBuilder.Entity<LeaveRequest>().Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        modelBuilder.Entity<OvertimeRequest>().Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        modelBuilder.Entity<UndertimeRequest>().Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.HasOne(r => r.Employee)
                  .WithMany(e => e.LeaveRequests)
                  .HasForeignKey(r => r.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.LeaveType)
                  .WithMany(t => t.LeaveRequests)
                  .HasForeignKey(r => r.LeaveTypeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.ReviewedBy)
                  .WithMany()
                  .HasForeignKey(r => r.ReviewedById)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OvertimeRequest>(entity =>
        {
            entity.Property(r => r.Hours).HasPrecision(5, 2);

            entity.HasOne(r => r.Employee)
                  .WithMany(e => e.OvertimeRequests)
                  .HasForeignKey(r => r.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.ReviewedBy)
                  .WithMany()
                  .HasForeignKey(r => r.ReviewedById)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UndertimeRequest>(entity =>
        {
            entity.Property(r => r.Hours).HasPrecision(5, 2);

            entity.HasOne(r => r.Employee)
                  .WithMany(e => e.UndertimeRequests)
                  .HasForeignKey(r => r.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.ReviewedBy)
                  .WithMany()
                  .HasForeignKey(r => r.ReviewedById)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
