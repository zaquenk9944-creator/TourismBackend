using Microsoft.EntityFrameworkCore;
using MyApp.Api.Models;

namespace MyApp.Api.Dal;

public class MyAppDbContext : DbContext
{
    public MyAppDbContext(DbContextOptions<MyAppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(user => user.Email)
            .IsUnique();

        modelBuilder.Entity<Role>()
            .HasIndex(role => role.NormalizedName)
            .IsUnique();

        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                RoleId = Guid.Parse("e5dce66c-012b-4b24-8a3c-458200971101"),
                Name = "Admin",
                NormalizedName = "ADMIN",
                CreatedAtUtc = DateTimeOffset.UnixEpoch
            },
            new Role
            {
                RoleId = Guid.Parse("e5dce66c-012b-4b24-8a3c-458200971102"),
                Name = "Customer",
                NormalizedName = "CUSTOMER",
                CreatedAtUtc = DateTimeOffset.UnixEpoch
            },
            new Role
            {
                RoleId = Guid.Parse("e5dce66c-012b-4b24-8a3c-458200971103"),
                Name = "Employee",
                NormalizedName = "EMPLOYEE",
                CreatedAtUtc = DateTimeOffset.UnixEpoch
            });

        modelBuilder.Entity<UserRole>()
            .HasIndex(userRole => new { userRole.UserId, userRole.RoleId })
            .IsUnique();

        modelBuilder.Entity<UserRole>()
            .HasOne(userRole => userRole.User)
            .WithMany(user => user.UserRoles)
            .HasForeignKey(userRole => userRole.UserId);

        modelBuilder.Entity<UserRole>()
            .HasOne(userRole => userRole.Role)
            .WithMany(role => role.UserRoles)
            .HasForeignKey(userRole => userRole.RoleId);

        modelBuilder.Entity<UserSession>()
            .HasIndex(session => session.TokenHash)
            .IsUnique();

        modelBuilder.Entity<UserSession>()
            .HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId);
    }
}
