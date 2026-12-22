using HaberPortali.Data;
using HaberPortali.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Repositories
{
    public class CommentRepository : GenericRepository<Comment>
    {
        public CommentRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<Comment>> GetAllWithDetailsAsync()
        {
            return await _context.Comments
                .Include(c => c.News)
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Comment>> GetApprovedByNewsIdAsync(int newsId)
        {
            return await _context.Comments
                .Include(c => c.User)
                .Where(c => c.NewsId == newsId && c.IsApproved)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<int> GetPendingCountAsync()
        {
            return await CountAsync(c => !c.IsApproved);
        }
    }
}