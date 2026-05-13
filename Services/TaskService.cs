using Lab6.Commands;
using Lab6.DTOs;
using Lab6.Models;
using Lab6.Attributes;
using Lab6.Repositories;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using TaskItemStatus = Lab6.Models.TaskStatus;

namespace Lab6.Services
{
    [LogMethod(Level = LogLevel.Information)]
    [MeasureTime(WarningThresholdMs = 500, ErrorThresholdMs = 2000)]
    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ICommentRepository _commentRepository;
        private readonly ILogger<TaskService> _logger;

        public TaskService(
            ITaskRepository taskRepository,
            ICommentRepository commentRepository,
            ILogger<TaskService> logger)
        {
            _taskRepository = taskRepository;
            _commentRepository = commentRepository;
            _logger = logger;
        }

        public async Task<TaskItemDto?> GetByIdWithCommentsAsync(int id)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            if (task == null) return null;

            var comments = await _commentRepository.GetByTaskIdAsync(id);

            return new TaskItemDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                CreatedDate = task.CreatedDate,
                ModifiedDate = task.ModifiedDate,
                Version = task.Version,
                CompletedAt = task.CompletedAt,
                Comments = comments.Select(c => new CommentDto
                {
                    Id = c.Id,
                    Text = c.Text,
                    CreatedAt = c.CreatedAt,
                    TaskItemId = c.TaskItemId
                }).ToList()
            };
        }

        public async Task<List<TaskHistoryEntryDto>?> GetTaskHistoryByTaskIdAsync(int id)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            if (task == null) return null;

            var historyEntries = await _taskRepository.GetTaskHistoryByTaskIdAsync(id);

            return historyEntries.Select(h => new TaskHistoryEntryDto
            {
                Id = h.Id,
                TaskItemId = h.TaskItemId,
                ChangedAt = h.ChangedAt,
                Field = h.Field,
                OldValue = h.OldValue,
                NewValue = h.NewValue,
                ChangedBy = h.ChangedBy
            }).ToList();
        }

        public async Task<List<TaskItem>> GetFilteredAsync(TaskItemFilterQuery query)
        {
            return await _taskRepository.GetFilteredAsync(query);
        }

        public async Task<TaskItem> CreateTaskAsync(TaskCreateRequest request, string? requestedBy = null)
        {
            var now = DateTime.UtcNow;
            var task = new TaskItem
            {
                Title = request.Title,
                Description = request.Description,
                Priority = request.Priority,
                Status = TaskItemStatus.Pending,
                CreatedDate = now,
                ModifiedDate = now,
                CompletedAt = null
            };

            var created = await _taskRepository.AddAsync(task);

            _logger.LogInformation("Task {TaskId} created by {RequestedBy}", created.Id, NormalizeActor(requestedBy));
            return created;
        }

        public async Task<TaskItem?> UpdateTaskAsync(int taskId, TaskUpdateRequest request, string? changedBy = null)
        {
            var actor = NormalizeActor(changedBy);
            var existing = await _taskRepository.GetByIdAsync(taskId);
            if (existing is null)
            {
                _logger.LogWarning("Task update skipped because task not found: {TaskId}", taskId);
                return null;
            }

            var oldPriority = existing.Priority;
            existing.Title = request.Title ?? existing.Title;
            existing.Description = request.Description ?? existing.Description;
            existing.Status = request.Status;
            existing.Priority = request.Priority;
            existing.CompletedAt = request.CompletedAt;
            existing.ModifiedDate = DateTime.UtcNow;

            var updated = await _taskRepository.UpdateAsync(existing, actor);
            if (updated is null)
            {
                _logger.LogWarning("Task update failed: {TaskId}", taskId);
                return null;
            }

            if (oldPriority != TaskPriority.Critical && updated.Priority == TaskPriority.Critical)
            {
                _logger.LogWarning(
                    "Task priority escalated to critical: {TaskId} by {ChangedBy}",
                    updated.Id,
                    actor);
            }
            else
            {
                _logger.LogInformation(
                    "Task updated: {TaskId} by {ChangedBy}",
                    updated.Id,
                    actor);
            }

            return updated;
        }

        public async Task<bool> DeleteTaskAsync(int id, string reason, string? deletedBy = null)
        {
            var actor = NormalizeActor(deletedBy);

            var deleted = await _taskRepository.DeleteAsync(id);
            if (deleted)
            {
                _logger.LogWarning(
                    "Task deleted: {TaskId} by {DeletedBy}; reason: {Reason}",
                    id,
                    actor,
                    reason);

                using (LogContext.PushProperty("IsAuditEvent", true))
                {
                    _logger.LogInformation(
                        "AUDIT task deletion: {TaskId} by {DeletedBy}; reason: {Reason}",
                        id,
                        actor,
                        reason);
                }
            }
            else
            {
                _logger.LogWarning("Task deletion skipped because task not found: {TaskId}", id);
            }

            return deleted;
        }

        public async Task<BulkOperationResult> BulkUpdateStatusAsync(BulkUpdateStatusCommand command)
        {
            var result = new BulkOperationResult
            {
                TotalProcessed = command.TaskIds.Count
            };

            if (!Enum.TryParse<Lab6.Models.TaskStatus>(command.NewStatus, true, out var newStatus))
            {
                foreach (var taskId in command.TaskIds)
                {
                    result.Errors.Add(new BulkOperationError
                    {
                        TaskId = taskId,
                        ErrorMessage = $"Invalid status: '{command.NewStatus}'."
                    });
                }

                result.FailedCount = result.TotalProcessed;
                _logger.LogWarning(
                    "Bulk status update rejected: invalid status {Status}; total items {TotalProcessed}",
                    command.NewStatus,
                    result.TotalProcessed);
                return result;
            }

            foreach (var taskId in command.TaskIds)
            {
                try
                {
                    var task = await _taskRepository.GetByIdAsync(taskId);
                    if (task == null)
                    {
                        result.Errors.Add(new BulkOperationError { TaskId = taskId, ErrorMessage = "Task not found." });
                        _logger.LogWarning("Bulk status update skipped task because not found: {TaskId}", taskId);
                        continue;
                    }

                    task.Status = newStatus;
                    task.ModifiedDate = DateTime.UtcNow;

                    if (newStatus == Lab6.Models.TaskStatus.Done)
                    {
                        task.CompletedAt = DateTime.UtcNow;
                    }

                    if (task.Priority == TaskPriority.Critical)
                    {
                        _logger.LogWarning(
                            "Task priority escalated to critical: {TaskId} by {ChangedBy}; reason: {Reason}",
                            taskId,
                            command.ChangedBy,
                            command.Comment ?? "bulk update");
                    }

                    var updated = await _taskRepository.UpdateAsync(task, command.ChangedBy);
                    if (updated == null)
                    {
                        result.Errors.Add(new BulkOperationError { TaskId = taskId, ErrorMessage = "Task update failed." });
                        _logger.LogWarning("Bulk status update failed for task: {TaskId}", taskId);
                        continue;
                    }

                    _logger.LogInformation(
                        "Task status updated in bulk: {TaskId} {Status} by {ChangedBy}",
                        taskId,
                        newStatus,
                        command.ChangedBy);

                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new BulkOperationError { TaskId = taskId, ErrorMessage = ex.Message });
                    _logger.LogError(ex, "Bulk status update threw exception for task: {TaskId}", taskId);
                }
            }

            result.FailedCount = result.TotalProcessed - result.SuccessCount;
            _logger.LogInformation(
                "Bulk status update completed: total {Total}; success {Success}; failed {Failed}",
                result.TotalProcessed,
                result.SuccessCount,
                result.FailedCount);

            return result;
        }

        public async Task<BulkOperationResult> BulkDeleteAsync(BulkDeleteCommand command)
        {
            var result = new BulkOperationResult
            {
                TotalProcessed = command.TaskIds.Count
            };

            foreach (var taskId in command.TaskIds)
            {
                try
                {
                    var deleted = await _taskRepository.DeleteAsync(taskId);
                    if (!deleted)
                    {
                        result.Errors.Add(new BulkOperationError { TaskId = taskId, ErrorMessage = "Task not found." });
                        _logger.LogWarning("Bulk delete skipped task because not found: {TaskId}", taskId);
                        continue;
                    }

                    _logger.LogWarning(
                        "Task deleted in bulk: {TaskId} by {DeletedBy}; reason: {Reason}",
                        taskId,
                        command.DeletedBy,
                        command.Reason);

                    using (LogContext.PushProperty("IsAuditEvent", true))
                    {
                        _logger.LogInformation(
                            "AUDIT task deletion: {TaskId} by {DeletedBy}; reason: {Reason}",
                            taskId,
                            command.DeletedBy,
                            command.Reason);
                    }

                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add(new BulkOperationError { TaskId = taskId, ErrorMessage = ex.Message });
                    _logger.LogError(ex, "Bulk delete threw exception for task: {TaskId}", taskId);
                }
            }

            result.FailedCount = result.TotalProcessed - result.SuccessCount;
            _logger.LogInformation(
                "Bulk delete completed: total {Total}; success {Success}; failed {Failed}",
                result.TotalProcessed,
                result.SuccessCount,
                result.FailedCount);

            return result;
        }

        public async Task<TaskStatisticsDto> GetStatisticsAsync()
        {
            var statistics = await _taskRepository.GetStatisticsAsync();
            _logger.LogInformation(
                "Statistics calculated: total {TotalTasks}; completion rate {CompletionRate}",
                statistics.TotalTasks,
                statistics.CompletionRate);
            return statistics;
        }

        [NoIntercept]
        public async Task<PriorityDistributionDto> GetPriorityDistributionAsync()
        {
            var distribution = await _taskRepository.GetPriorityDistributionAsync();
            _logger.LogInformation("Priority distribution calculated");
            return distribution;
        }

        private static string NormalizeActor(string? actor) => string.IsNullOrWhiteSpace(actor) ? "system" : actor;
    }
}


