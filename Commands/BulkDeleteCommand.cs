using System.ComponentModel.DataAnnotations;

namespace Lab6.Commands
{
    public class BulkDeleteCommand
    {
        [Required]
        [MinLength(1)]
        public List<int> TaskIds { get; set; } = new();

        [Required]
        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        [StringLength(100)]
        public string DeletedBy { get; set; } = "system";
    }
}


