using Lab6.DTOs;
using Lab6.Models;

namespace Lab6.Repositories
{
    public interface ITaskRepository
    {
        Task<List<TaskItem>> GetAllAsync();
        Task<TaskItem?> GetByIdAsync(int id);
        Task<TaskItem> AddAsync(TaskItem item);
        Task<TaskItem?> UpdateAsync(TaskItem item, string changedBy = "system");
        Task<bool> DeleteAsync(int id);
        Task<List<TaskItem>> GetByStatusAsync(Lab6.Models.TaskStatus status);
        Task<List<TaskItem>> GetHighPriorityAsync();
        Task<TaskItem?> GetByIdWithCommentsAsync(int id);
        Task<List<TaskHistoryEntry>> GetTaskHistoryByTaskIdAsync(int taskId);
        Task<TaskHistoryEntry> AddTaskHistoryEntryAsync(TaskHistoryEntry entry);
        Task<List<TaskItem>> GetFilteredAsync(TaskItemFilterQuery query);
        Task<TaskStatisticsDto> GetStatisticsAsync();
        Task<PriorityDistributionDto> GetPriorityDistributionAsync();
    }
}


