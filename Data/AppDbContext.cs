using Microsoft.EntityFrameworkCore;
using Lab6.Models;

namespace Lab6.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<TaskItem> Tasks { get; set; } = null!;
        public DbSet<Comment> Comments { get; set; } = null!;
        public DbSet<TaskHistoryEntry> TaskHistoryEntries { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TaskItem>(entity =>
            {
                entity.ToTable("tasks");
                entity.HasKey(t => t.Id);

                entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
                entity.Property(t => t.Description).HasMaxLength(1000);
                entity.Property(t => t.Status).IsRequired().HasDefaultValue(Lab6.Models.TaskStatus.Pending);
                entity.Property(t => t.Priority).IsRequired().HasDefaultValue(TaskPriority.Medium);
                entity.Property(t => t.CreatedDate).IsRequired();
                entity.Property(t => t.ModifiedDate).IsRequired();
                entity.Property(t => t.Version).IsRequired().HasDefaultValue(0);

                entity.HasIndex(t => t.Status);
                entity.HasIndex(t => t.Priority);
                entity.HasIndex(t => t.CreatedDate);

                entity.HasMany(t => t.Comments)
                      .WithOne(c => c.Task)
                      .HasForeignKey(c => c.TaskItemId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(t => t.TaskHistoryEntries)
                      .WithOne(h => h.TaskItem)
                      .HasForeignKey(h => h.TaskItemId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Comment>(entity =>
            {
                entity.ToTable("comments");
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Id).ValueGeneratedOnAdd();
                entity.Property(c => c.Text).IsRequired().HasMaxLength(1000);
                entity.Property(c => c.CreatedAt).IsRequired();
                entity.Property(c => c.TaskItemId).IsRequired();

                entity.HasIndex(c => c.TaskItemId);
            });

            modelBuilder.Entity<TaskHistoryEntry>(entity =>
            {
                entity.ToTable("task_history_entries");
                entity.HasKey(h => h.Id);
                entity.Property(h => h.Id).ValueGeneratedOnAdd();

                entity.Property(h => h.TaskItemId).IsRequired();
                entity.Property(h => h.ChangedAt).IsRequired();
                entity.Property(h => h.Field).IsRequired().HasMaxLength(100);
                entity.Property(h => h.OldValue).IsRequired().HasMaxLength(1000);
                entity.Property(h => h.NewValue).IsRequired().HasMaxLength(1000);
                entity.Property(h => h.ChangedBy).IsRequired().HasMaxLength(100).HasDefaultValue("system");

                entity.HasIndex(h => h.TaskItemId);
                entity.HasIndex(h => h.ChangedAt);
            });
        }
    }
}


