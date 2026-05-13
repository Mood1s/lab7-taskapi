using Lab6.Models;

namespace Lab6.Repositories
{
    public interface ICommentRepository
    {
        Task<Comment> AddAsync(Comment comment);
        Task<List<Comment>> GetByTaskIdAsync(int taskId);
        Task<bool> DeleteAsync(int id);
        Task<Comment?> GetByIdAsync(int id);
    }
}


