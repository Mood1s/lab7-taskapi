using System.ComponentModel.DataAnnotations;

namespace Lab6.Commands
{
    public class BulkUpdateStatusCommand
    {
        [Required]
        [MinLength(1)]
        public List<int> TaskIds { get; set; } = new();

        [Required]
        [StringLength(50)]
        public string NewStatus { get; set; } = string.Empty;

        [StringLength(100)]
        public string ChangedBy { get; set; } = "system";

        [StringLength(500)]
        public string? Comment { get; set; }
    }
}


