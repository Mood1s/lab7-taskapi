using Lab6.Data;
using Lab6.DTOs;
using Lab6.Models;
using Lab6.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using TaskStatus = Lab6.Models.TaskStatus;

namespace Lab6.Tests.Repositories;

public class TaskRepositoryHistoryAndFilterTests
{
    [Test]
    public async Task UpdateAsyncShouldCreateHistoryEntryWhenStatusChanges()
    {
        await using var context = CreateContext();
        var repository = new TaskRepository(context);

        var createdDate = DateTime.UtcNow.AddDays(-2);
        var originalTask = new TaskItem
        {
            Id = 1,
            Title = "Task",
            Description = "Desc",
            Status = TaskStatus.Pending,
            Priority = TaskPriority.Medium,
            CreatedDate = createdDate,
            ModifiedDate = createdDate,
            Version = 0,
            CompletedAt = null
        };

        context.Tasks.Add(originalTask);
        await context.SaveChangesAsync();

        var updatedTask = new TaskItem
        {
            Id = 1,
            Title = "Task",
            Description = "Desc",
            Status = TaskStatus.InProgress,
            Priority = TaskPriority.Medium,
            CreatedDate = createdDate,
            ModifiedDate = DateTime.UtcNow,
            Version = 0,
            CompletedAt = null
        };

        await repository.UpdateAsync(updatedTask, "tester");

        var history = await context.TaskHistoryEntries.ToListAsync();

        Assert.That(history, Has.Count.EqualTo(1));
        Assert.That(history[0].Field, Is.EqualTo("Status"));
        Assert.That(history[0].OldValue, Is.EqualTo(TaskStatus.Pending.ToString()));
        Assert.That(history[0].NewValue, Is.EqualTo(TaskStatus.InProgress.ToString()));
        Assert.That(history[0].ChangedBy, Is.EqualTo("tester"));
    }

    [Test]
    public async Task GetFilteredAsyncShouldReturnOnlyOverdueTasksWhenIsOverdueTrue()
    {
        await using var context = CreateContext();
        var repository = new TaskRepository(context);
        var now = DateTime.UtcNow;

        context.Tasks.AddRange(
            new TaskItem
            {
                Id = 1,
                Title = "Overdue pending",
                Description = "A",
                Status = TaskStatus.Pending,
                Priority = TaskPriority.Low,
                CreatedDate = now.AddDays(-10),
                ModifiedDate = now.AddDays(-10)
            },
            new TaskItem
            {
                Id = 2,
                Title = "Overdue in progress",
                Description = "B",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.Medium,
                CreatedDate = now.AddDays(-8),
                ModifiedDate = now.AddDays(-8)
            },
            new TaskItem
            {
                Id = 3,
                Title = "Recent pending",
                Description = "C",
                Status = TaskStatus.Pending,
                Priority = TaskPriority.High,
                CreatedDate = now.AddDays(-2),
                ModifiedDate = now.AddDays(-2)
            },
            new TaskItem
            {
                Id = 4,
                Title = "Done task",
                Description = "D",
                Status = TaskStatus.Done,
                Priority = TaskPriority.Critical,
                CreatedDate = now.AddDays(-20),
                ModifiedDate = now.AddDays(-1),
                CompletedAt = now.AddDays(-1)
            });

        await context.SaveChangesAsync();

        var query = new TaskItemFilterQuery
        {
            IsOverdue = true,
            Page = 1,
            PageSize = 10
        };

        var result = await repository.GetFilteredAsync(query);
        var ids = result.Select(t => t.Id).OrderBy(id => id).ToList();

        Assert.That(ids, Is.EqualTo(new List<int> { 1, 2 }));
    }

    [Test]
    public async Task GetFilteredAsyncShouldSortByPriorityCorrectlyWhenSortByPriority()
    {
        await using var context = CreateContext();
        var repository = new TaskRepository(context);
        var now = DateTime.UtcNow;

        context.Tasks.AddRange(
            new TaskItem
            {
                Id = 1,
                Title = "High",
                Description = "A",
                Status = TaskStatus.Pending,
                Priority = TaskPriority.High,
                CreatedDate = now.AddDays(-3),
                ModifiedDate = now.AddDays(-3)
            },
            new TaskItem
            {
                Id = 2,
                Title = "Low",
                Description = "B",
                Status = TaskStatus.Pending,
                Priority = TaskPriority.Low,
                CreatedDate = now.AddDays(-2),
                ModifiedDate = now.AddDays(-2)
            },
            new TaskItem
            {
                Id = 3,
                Title = "Critical",
                Description = "C",
                Status = TaskStatus.Pending,
                Priority = TaskPriority.Critical,
                CreatedDate = now.AddDays(-1),
                ModifiedDate = now.AddDays(-1)
            });

        await context.SaveChangesAsync();

        var query = new TaskItemFilterQuery
        {
            SortBy = "priority",
            SortDescending = false,
            Page = 1,
            PageSize = 10
        };

        var result = await repository.GetFilteredAsync(query);
        var ids = result.Select(t => t.Id).ToList();

        Assert.That(ids, Is.EqualTo(new List<int> { 2, 1, 3 }));
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}


