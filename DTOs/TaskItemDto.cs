using Lab6.Models;

namespace Lab6.DTOs
{
    public class TaskItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Lab6.Models.TaskStatus Status { get; set; }
        public Lab6.Models.TaskPriority Priority { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime ModifiedDate { get; set; }
        public int Version { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<CommentDto> Comments { get; set; } = new();
    }
}



