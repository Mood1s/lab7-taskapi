namespace Lab6.Models
{
    public class TaskHistoryEntry
    {
        public int Id { get; set; }
        public int TaskItemId { get; set; }
        public DateTime ChangedAt { get; set; }
        public string Field { get; set; } = string.Empty;
        public string OldValue { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
        public string ChangedBy { get; set; } = "system";

        public TaskItem? TaskItem { get; set; }
    }
}


