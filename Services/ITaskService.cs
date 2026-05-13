using Lab6.Commands;
using Lab6.DTOs;
using Lab6.Models;
using System.ComponentModel.DataAnnotations;

namespace Lab6.Services
{
    public interface ITaskService
    {
        Task<TaskItemDto?> GetByIdWithCommentsAsync(int id);
        Task<List<TaskHistoryEntryDto>?> GetTaskHistoryByTaskIdAsync(int id);
        Task<List<TaskItem>> GetFilteredAsync([Required] TaskItemFilterQuery query);
        Task<TaskItem> CreateTaskAsync([Required] TaskCreateRequest request, string? requestedBy = null);
        Task<TaskItem?> UpdateTaskAsync(int taskId, [Required] TaskUpdateRequest request, string? changedBy = null);
        Task<bool> DeleteTaskAsync(int id, [Required] string reason, string? deletedBy = null);
        Task<BulkOperationResult> BulkUpdateStatusAsync([Required] BulkUpdateStatusCommand command);
        Task<BulkOperationResult> BulkDeleteAsync([Required] BulkDeleteCommand command);
        Task<TaskStatisticsDto> GetStatisticsAsync();
        Task<PriorityDistributionDto> GetPriorityDistributionAsync();
    }
}


