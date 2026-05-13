namespace Lab6.Models 
{
    public enum TaskStatus { Pending, InProgress, Done }
    public enum TaskPriority { Low, Medium, High, Critical }

    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public TaskStatus Status { get; set; } = TaskStatus.Pending;
        public TaskPriority Priority { get; set; } = TaskPriority.Medium;
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }
        public int Version { get; set; } = 0;
        public DateTime? CompletedAt { get; set; }
        public List<Comment> Comments { get; set; } = new();
        public List<TaskHistoryEntry> TaskHistoryEntries { get; set; } = new();
    }
}


