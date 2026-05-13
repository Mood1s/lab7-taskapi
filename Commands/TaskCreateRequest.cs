using Lab6.Models;
using System.ComponentModel.DataAnnotations;

namespace Lab6.Commands;

public class TaskCreateRequest
{
    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
}

