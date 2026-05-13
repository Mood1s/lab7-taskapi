using Lab6.Commands;
using Lab6.Models;
using Lab6.Repositories;
using Lab6.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using TaskStatus = Lab6.Models.TaskStatus;

namespace Lab6.Tests.Services;

public class TaskServiceBulkOperationsTests
{
    [Test]
    public async Task BulkUpdateStatusAsyncShouldProcessPartialSuccessWhenSomeTasksInvalid()
    {
        var taskRepository = new Mock<ITaskRepository>();
        var commentRepository = new Mock<ICommentRepository>();
        var logger = new Mock<ILogger<TaskService>>();
        var service = new TaskService(taskRepository.Object, commentRepository.Object, logger.Object);

        var firstTask = CreateTask(1, TaskStatus.Pending);
        var thirdTask = CreateTask(3, TaskStatus.InProgress);

        taskRepository.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(firstTask);
        taskRepository.Setup(r => r.GetByIdAsync(2)).ReturnsAsync((TaskItem?)null);
        taskRepository.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(thirdTask);
        taskRepository.Setup(r => r.UpdateAsync(It.IsAny<TaskItem>(), It.IsAny<string>()))
            .ReturnsAsync((TaskItem task, string _) => task);

        var command = new BulkUpdateStatusCommand
        {
            TaskIds = new List<int> { 1, 2, 3 },
            NewStatus = "Done",
            ChangedBy = "bulk-user"
        };

        var result = await service.BulkUpdateStatusAsync(command);

        Assert.That(result.TotalProcessed, Is.EqualTo(3));
        Assert.That(result.SuccessCount, Is.EqualTo(2));
        Assert.That(result.FailedCount, Is.EqualTo(1));
        Assert.That(result.Errors, Has.Count.EqualTo(1));
        Assert.That(result.Errors[0].TaskId, Is.EqualTo(2));
        taskRepository.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>(), "bulk-user"), Times.Exactly(2));
    }

    [Test]
    public async Task BulkUpdateStatusAsyncShouldAddHistoryForEachUpdatedTask()
    {
        var taskRepository = new Mock<ITaskRepository>();
        var commentRepository = new Mock<ICommentRepository>();
        var logger = new Mock<ILogger<TaskService>>();
        var service = new TaskService(taskRepository.Object, commentRepository.Object, logger.Object);

        var updatedTasks = new List<TaskItem>();

        taskRepository.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(CreateTask(10, TaskStatus.Pending));
        taskRepository.Setup(r => r.GetByIdAsync(11)).ReturnsAsync(CreateTask(11, TaskStatus.Pending));
        taskRepository.Setup(r => r.UpdateAsync(It.IsAny<TaskItem>(), It.IsAny<string>()))
            .Callback<TaskItem, string>((task, _) => updatedTasks.Add(task))
            .ReturnsAsync((TaskItem task, string _) => task);

        var command = new BulkUpdateStatusCommand
        {
            TaskIds = new List<int> { 10, 11 },
            NewStatus = "InProgress",
            ChangedBy = "history-user"
        };

        var result = await service.BulkUpdateStatusAsync(command);

        Assert.That(result.SuccessCount, Is.EqualTo(2));
        Assert.That(result.FailedCount, Is.EqualTo(0));
        Assert.That(updatedTasks, Has.Count.EqualTo(2));
        Assert.That(updatedTasks.All(t => t.Status == TaskStatus.InProgress), Is.True);
        taskRepository.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>(), "history-user"), Times.Exactly(2));
    }

    private static TaskItem CreateTask(int id, TaskStatus status)
    {
        var now = DateTime.UtcNow.AddDays(-2);
        return new TaskItem
        {
            Id = id,
            Title = $"Task {id}",
            Description = "Test",
            Status = status,
            Priority = TaskPriority.Medium,
            CreatedDate = now,
            ModifiedDate = now
        };
    }

    [Test]
    public async Task CreateTaskAsyncShouldLogCreatedTaskWithFields()
    {
        var taskRepository = new Mock<ITaskRepository>();
        var commentRepository = new Mock<ICommentRepository>();
        var logger = new Mock<ILogger<TaskService>>();
        var service = new TaskService(taskRepository.Object, commentRepository.Object, logger.Object);

        var createdTask = new TaskItem
        {
            Id = 777,
            Title = "Created task",
            Description = "Desc",
            Priority = TaskPriority.High,
            Status = TaskStatus.Pending,
            CreatedDate = DateTime.UtcNow,
            ModifiedDate = DateTime.UtcNow
        };

        taskRepository.Setup(r => r.AddAsync(It.IsAny<TaskItem>())).ReturnsAsync(createdTask);

        var input = new TaskItem
        {
            Title = "Created task",
            Description = "Desc",
            Priority = TaskPriority.High,
            Status = TaskStatus.Pending
        };

        var request = new TaskCreateRequest
        {
            Title = input.Title,
            Description = input.Description,
            Priority = input.Priority
        };

        var result = await service.CreateTaskAsync(request, "creator-user");

        Assert.That(result.Id, Is.EqualTo(777));

        var hasCreateLog = logger.Invocations.Any(invocation =>
            invocation.Method.Name == "Log"
            && invocation.Arguments.Count >= 3
            && invocation.Arguments[0] is LogLevel level
            && level == LogLevel.Information
            && invocation.Arguments[2]?.ToString()?.Contains("Task 777 created by creator-user", StringComparison.Ordinal) == true);

        Assert.That(hasCreateLog, Is.True);
    }

    [Test]
    public async Task UpdateTaskAsyncShouldLogWarningWhenTaskMissing()
    {
        var taskRepository = new Mock<ITaskRepository>();
        var commentRepository = new Mock<ICommentRepository>();
        var logger = new Mock<ILogger<TaskService>>();
        var service = new TaskService(taskRepository.Object, commentRepository.Object, logger.Object);

        taskRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((TaskItem?)null);

        var update = new TaskUpdateRequest
        {
            Title = "Missing",
            Description = "Desc",
            Priority = TaskPriority.Medium,
            Status = TaskStatus.Pending
        };

        var result = await service.UpdateTaskAsync(999, update, "updater-user");

        Assert.That(result, Is.Null);

        var hasMissingTaskWarning = logger.Invocations.Any(invocation =>
            invocation.Method.Name == "Log"
            && invocation.Arguments.Count >= 3
            && invocation.Arguments[0] is LogLevel level
            && level == LogLevel.Warning
            && invocation.Arguments[2]?.ToString()?.Contains("Task update skipped because task not found: 999", StringComparison.Ordinal) == true);

        Assert.That(hasMissingTaskWarning, Is.True);
    }
}


