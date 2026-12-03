using Microsoft.EntityFrameworkCore;
using UnidadPastoral.Api.Models;

namespace UnidadPastoral.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Parish> Parishes => Set<Parish>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<PhotoAlbum> PhotoAlbums => Set<PhotoAlbum>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<PastoraleActivity> PastoraleActivities => Set<PastoraleActivity>();
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<PublisherAccount> PublisherAccounts => Set<PublisherAccount>();
    public DbSet<PublisherParishAssignment> PublisherParishAssignments => Set<PublisherParishAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Parish>().HasIndex(p => p.Slug).IsUnique();
        modelBuilder.Entity<Post>().HasIndex(p => p.Slug).IsUnique();
        modelBuilder.Entity<CalendarEvent>()
            .HasOne<Post>()
            .WithOne()
            .HasForeignKey<CalendarEvent>(calendarEvent => calendarEvent.PostId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<CalendarEvent>()
            .Property(calendarEvent => calendarEvent.TimeZoneId)
            .HasMaxLength(100)
            .HasDefaultValue("Europe/Brussels");
        modelBuilder.Entity<AdminUser>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<PublisherAccount>(entity =>
        {
            entity.HasIndex(account => account.Auth0Subject).IsUnique();
            entity.Property(account => account.Auth0Subject).HasMaxLength(255);
            entity.Property(account => account.Email).HasMaxLength(320);
            entity.Property(account => account.DisplayName).HasMaxLength(200);
            entity.Property(account => account.Role).HasConversion<string>().HasMaxLength(32);
            entity.Property(account => account.Status).HasConversion<string>().HasMaxLength(32);
        });
        modelBuilder.Entity<PublisherParishAssignment>(entity =>
        {
            entity.HasKey(assignment => new { assignment.PublisherAccountId, assignment.ParishId });
            entity.HasOne(assignment => assignment.PublisherAccount)
                .WithMany(account => account.ParishAssignments)
                .HasForeignKey(assignment => assignment.PublisherAccountId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(assignment => assignment.Parish)
                .WithMany()
                .HasForeignKey(assignment => assignment.ParishId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
