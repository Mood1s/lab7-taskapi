using Lab6.Models;
using System.ComponentModel.DataAnnotations;
using TaskItemStatus = Lab6.Models.TaskStatus;

namespace Lab6.Commands;

public class TaskUpdateRequest
{
    [StringLength(200, MinimumLength = 3)]
    public string? Title { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required]
    public TaskItemStatus Status { get; set; }

    [Required]
    public TaskPriority Priority { get; set; }

    public DateTime? CompletedAt { get; set; }
}

