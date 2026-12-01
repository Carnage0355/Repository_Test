using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using TaskFlow.Api.Domain.Entities;

namespace TaskFlow.Api.Data;

public class TaskFlowDbContext(DbContextOptions<TaskFlowDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Code)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasIndex(p => p.Code)
                .IsUnique();

            entity.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(p => p.Summary)
                .HasMaxLength(1000);
        });

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.ToTable("Tasks");
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(t => t.AcceptanceCriteria)
                .HasMaxLength(2000);

            entity.Property(t => t.AssigneeHandle)
                .HasMaxLength(80);

            entity.Property(t => t.EstimatedHours)
                .HasPrecision(6, 2);

            entity.Property(t => t.Stage)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.Property(t => t.Priority)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.HasOne(t => t.Project)
                .WithMany(p => p.Tasks)
                .HasForeignKey(t => t.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(entity =>
        {
            entity.ToTable("Comments");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Body)
                .IsRequired()
                .HasMaxLength(2000);

            entity.Property(c => c.AuthorHandle)
                .IsRequired()
                .HasMaxLength(80);

            entity.HasOne(c => c.TaskItem)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TaskItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}