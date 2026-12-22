using HaberPortali.Data;
using HaberPortali.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Repositories
{
    public class BookmarkRepository : GenericRepository<Bookmark>
    {
        public BookmarkRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<Bookmark>> GetByUserIdAsync(string userId)
        {
            return await _context.Bookmarks
                .Include(b => b.News)
                    .ThenInclude(n => n!.Category)
                .Where(b => b.UserId == userId && b.News != null && b.News.IsPublished)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        public async Task<Bookmark?> GetByUserAndNewsAsync(string userId, int newsId)
        {
            return await FirstOrDefaultAsync(b => b.UserId == userId && b.NewsId == newsId);
        }

        public async Task<bool> IsBookmarkedAsync(string userId, int newsId)
        {
            return await AnyAsync(b => b.UserId == userId && b.NewsId == newsId);
        }
    }
}