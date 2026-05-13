using Lab6.Commands;
using Lab6.DTOs;
using System.ComponentModel.DataAnnotations;

namespace Lab6.Services
{
    public interface ICommentService
    {
        Task<CommentDto> CreateAsync([Required] CommentCreateCommand command);
        Task<List<CommentDto>> GetByTaskIdAsync(int taskId);
        Task<DeleteCommentResponse> DeleteAsync(int id);
    }
}


