using Microsoft.EntityFrameworkCore;
using Lab6.Data;
using Lab6.DTOs;
using Lab6.Models;

namespace Lab6.Repositories
{
    public class TaskRepository : ITaskRepository
    {
        private readonly AppDbContext _context;
        public TaskRepository(AppDbContext context) { _context = context; }

        public async Task<List<TaskItem>> GetAllAsync() => await _context.Tasks.AsNoTracking().ToListAsync();
        public async Task<TaskItem?> GetByIdAsync(int id) => await _context.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        public async Task<TaskItem> AddAsync(TaskItem item) { _context.Tasks.Add(item); await _context.SaveChangesAsync(); return item; }
        public async Task<TaskItem?> UpdateAsync(TaskItem item, string changedBy = "system")
        {
            var existing = await _context.Tasks.FindAsync(item.Id);
            if (existing == null) return null;

            var now = DateTime.UtcNow;
            var historyEntries = new List<TaskHistoryEntry>();

            if (!string.Equals(existing.Title, item.Title, StringComparison.Ordinal))
            {
                historyEntries.Add(CreateHistoryEntry(existing.Id, now, "Title", existing.Title, item.Title, changedBy));
            }

            if (existing.Status != item.Status)
            {
                historyEntries.Add(CreateHistoryEntry(existing.Id, now, "Status", existing.Status.ToString(), item.Status.ToString(), changedBy));
            }

            if (existing.Priority != item.Priority)
            {
                historyEntries.Add(CreateHistoryEntry(existing.Id, now, "Priority", existing.Priority.ToString(), item.Priority.ToString(), changedBy));
            }

            _context.Entry(existing).CurrentValues.SetValues(item);

            if (historyEntries.Count > 0)
            {
                _context.TaskHistoryEntries.AddRange(historyEntries);
            }

            await _context.SaveChangesAsync();
            return existing;
        }
        public async Task<bool> DeleteAsync(int id) { var task = await _context.Tasks.FindAsync(id); if (task == null) return false; _context.Tasks.Remove(task); await _context.SaveChangesAsync(); return true; }
        public async Task<List<TaskItem>> GetByStatusAsync(Lab6.Models.TaskStatus status) => await _context.Tasks.AsNoTracking().Where(t => t.Status == status).ToListAsync();
        public async Task<List<TaskItem>> GetHighPriorityAsync() => await _context.Tasks.AsNoTracking().Where(t => t.Priority == TaskPriority.High || t.Priority == TaskPriority.Critical).ToListAsync();
        public async Task<TaskItem?> GetByIdWithCommentsAsync(int id) =>
            await _context.Tasks.AsNoTracking().Include(t => t.Comments).FirstOrDefaultAsync(t => t.Id == id);

        public async Task<List<TaskHistoryEntry>> GetTaskHistoryByTaskIdAsync(int taskId) =>
            await _context.TaskHistoryEntries
                .AsNoTracking()
                .Where(h => h.TaskItemId == taskId)
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();

        public async Task<TaskHistoryEntry> AddTaskHistoryEntryAsync(TaskHistoryEntry entry)
        {
            _context.TaskHistoryEntries.Add(entry);
            await _context.SaveChangesAsync();
            return entry;
        }

        public async Task<List<TaskItem>> GetFilteredAsync(TaskItemFilterQuery query)
        {
            var tasksQuery = _context.Tasks.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<Lab6.Models.TaskStatus>(query.Status, true, out var status))
            {
                tasksQuery = tasksQuery.Where(t => t.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(query.Priority) && Enum.TryParse<TaskPriority>(query.Priority, true, out var priority))
            {
                tasksQuery = tasksQuery.Where(t => t.Priority == priority);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim();
                tasksQuery = tasksQuery.Where(t => t.Title.Contains(search) || t.Description.Contains(search));
            }

            if (query.CreatedAfter.HasValue)
            {
                tasksQuery = tasksQuery.Where(t => t.CreatedDate >= query.CreatedAfter.Value);
            }

            if (query.CreatedBefore.HasValue)
            {
                tasksQuery = tasksQuery.Where(t => t.CreatedDate <= query.CreatedBefore.Value);
            }

            if (query.IsOverdue == true)
            {
                var overdueThreshold = DateTime.UtcNow.AddDays(-7);
                tasksQuery = tasksQuery.Where(t =>
                    (t.Status == Lab6.Models.TaskStatus.Pending || t.Status == Lab6.Models.TaskStatus.InProgress)
                    && t.CompletedAt == null
                    && t.CreatedDate < overdueThreshold);
            }

            tasksQuery = ApplySorting(tasksQuery, query.SortBy, query.SortDescending);

            var page = query.Page < 1 ? 1 : query.Page;
            var pageSize = query.PageSize < 1 ? 10 : Math.Min(query.PageSize, 100);

            tasksQuery = tasksQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize);

            return await tasksQuery.ToListAsync();
        }

        public async Task<TaskStatisticsDto> GetStatisticsAsync()
        {
            var overdueThreshold = DateTime.UtcNow.AddDays(-7);

            var totalTasks = await _context.Tasks.CountAsync();
            var pendingTasks = await _context.Tasks.CountAsync(t => t.Status == Lab6.Models.TaskStatus.Pending);
            var inProgressTasks = await _context.Tasks.CountAsync(t => t.Status == Lab6.Models.TaskStatus.InProgress);
            var doneTasks = await _context.Tasks.CountAsync(t => t.Status == Lab6.Models.TaskStatus.Done);
            var overdueTasks = await _context.Tasks.CountAsync(t =>
                (t.Status == Lab6.Models.TaskStatus.Pending || t.Status == Lab6.Models.TaskStatus.InProgress)
                && t.CompletedAt == null
                && t.CreatedDate < overdueThreshold);

            var completionDurations = await _context.Tasks
                .AsNoTracking()
                .Where(t => t.CompletedAt != null)
                .Select(t => new { t.CreatedDate, CompletedAt = t.CompletedAt!.Value })
                .ToListAsync();

            var averageCompletionTime = completionDurations.Count == 0
                ? TimeSpan.Zero
                : TimeSpan.FromTicks(Convert.ToInt64(completionDurations.Average(t => (t.CompletedAt - t.CreatedDate).Ticks)));

            return new TaskStatisticsDto
            {
                TotalTasks = totalTasks,
                PendingTasks = pendingTasks,
                InProgressTasks = inProgressTasks,
                DoneTasks = doneTasks,
                CompletionRate = totalTasks == 0 ? 0 : (doneTasks * 100.0) / totalTasks,
                OverdueTasks = overdueTasks,
                AverageCompletionTime = averageCompletionTime
            };
        }

        public async Task<PriorityDistributionDto> GetPriorityDistributionAsync()
        {
            var distribution = Enum.GetValues<TaskPriority>()
                .ToDictionary(priority => priority.ToString(), _ => 0);

            var grouped = await _context.Tasks
                .AsNoTracking()
                .GroupBy(t => t.Priority)
                .Select(g => new { Priority = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var item in grouped)
            {
                distribution[item.Priority.ToString()] = item.Count;
            }

            return new PriorityDistributionDto
            {
                Distribution = distribution
            };
        }

        private static TaskHistoryEntry CreateHistoryEntry(int taskId, DateTime changedAt, string field, string oldValue, string newValue, string changedBy) =>
            new()
            {
                TaskItemId = taskId,
                ChangedAt = changedAt,
                Field = field,
                OldValue = oldValue,
                NewValue = newValue,
                ChangedBy = string.IsNullOrWhiteSpace(changedBy) ? "system" : changedBy
            };

        private static IQueryable<TaskItem> ApplySorting(IQueryable<TaskItem> query, string? sortBy, bool sortDescending)
        {
            var sortField = sortBy?.Trim().ToLowerInvariant();

            return sortField switch
            {
                "modifieddate" => sortDescending ? query.OrderByDescending(t => t.ModifiedDate) : query.OrderBy(t => t.ModifiedDate),
                "priority" => sortDescending ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
                "status" => sortDescending ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
                "title" => sortDescending ? query.OrderByDescending(t => t.Title) : query.OrderBy(t => t.Title),
                "createddate" => sortDescending ? query.OrderByDescending(t => t.CreatedDate) : query.OrderBy(t => t.CreatedDate),
                _ => query.OrderByDescending(t => t.CreatedDate)
            };
        }
    }
}


