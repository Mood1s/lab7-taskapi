using Lab6.Data;
using Lab6.Models;
using Lab6.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using TaskStatus = Lab6.Models.TaskStatus;

namespace Lab6.Tests.Repositories;

public class TaskRepositoryStatisticsTests
{
    [Test]
    public async Task GetStatisticsAsyncShouldCalculateCorrectCompletionRate()
    {
        await using var context = CreateContext();
        var repository = new TaskRepository(context);
        var now = DateTime.UtcNow;

        context.Tasks.AddRange(
            CreateTask(1, TaskStatus.Done, now.AddDays(-5), now.AddDays(-3)),
            CreateTask(2, TaskStatus.Done, now.AddDays(-4), now.AddDays(-1)),
            CreateTask(3, TaskStatus.Pending, now.AddDays(-2), null),
            CreateTask(4, TaskStatus.InProgress, now.AddDays(-1), null));

        await context.SaveChangesAsync();

        var result = await repository.GetStatisticsAsync();

        Assert.That(result.TotalTasks, Is.EqualTo(4));
        Assert.That(result.DoneTasks, Is.EqualTo(2));
        Assert.That(result.CompletionRate, Is.EqualTo(50.0));
    }

    [Test]
    public async Task GetStatisticsAsyncShouldCalculateCorrectAverageCompletionTime()
    {
        await using var context = CreateContext();
        var repository = new TaskRepository(context);
        var now = DateTime.UtcNow;

        context.Tasks.AddRange(
            CreateTask(1, TaskStatus.Done, now.AddDays(-6), now.AddDays(-4)),
            CreateTask(2, TaskStatus.Done, now.AddDays(-5), now.AddDays(-1)),
            CreateTask(3, TaskStatus.Pending, now.AddDays(-2), null));

        await context.SaveChangesAsync();

        var result = await repository.GetStatisticsAsync();

        Assert.That(result.AverageCompletionTime, Is.EqualTo(TimeSpan.FromDays(3)));
    }

    private static TaskItem CreateTask(int id, TaskStatus status, DateTime createdDate, DateTime? completedAt)
    {
        return new TaskItem
        {
            Id = id,
            Title = $"Task {id}",
            Description = "Test",
            Status = status,
            Priority = TaskPriority.Medium,
            CreatedDate = createdDate,
            ModifiedDate = createdDate,
            CompletedAt = completedAt
        };
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}


