using HaberPortali.Data;
using HaberPortali.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Repositories
{
    public class NewsRepository : GenericRepository<News>
    {
        public NewsRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<News>> GetAllWithDetailsAsync()
        {
            return await _context.News
                .Include(n => n.Category)
                .Include(n => n.User)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<News?> GetByIdWithDetailsAsync(int id)
        {
            return await _context.News
                .Include(n => n.Category)
                .Include(n => n.User)
                .Include(n => n.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(n => n.Id == id);
        }

        public async Task<List<News>> GetPublishedAsync(int? categoryId = null, string? search = null)
        {
            var query = _context.News
                .Include(n => n.Category)
                .Include(n => n.User)
                .Where(n => n.IsPublished);

            if (categoryId.HasValue)
            {
                query = query.Where(n => n.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(n =>
                    n.Title.Contains(term) ||
                    n.Summary.Contains(term) ||
                    n.Content.Contains(term));
            }

            return await query
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<News>> GetFeaturedAsync(int count = 5)
        {
            return await _context.News
                .Include(n => n.Category)
                .Include(n => n.User)
                .Where(n => n.IsPublished && n.IsFeatured)
                .OrderByDescending(n => n.CreatedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<List<News>> GetBreakingAsync(int count = 5)
        {
            return await _context.News
                .Include(n => n.Category)
                .Where(n => n.IsPublished && n.IsBreaking)
                .OrderByDescending(n => n.CreatedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<List<News>> GetMostViewedAsync(int count = 5)
        {
            return await _context.News
                .Include(n => n.Category)
                .Where(n => n.IsPublished)
                .OrderByDescending(n => n.ViewCount)
                .ThenByDescending(n => n.CreatedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<List<News>> GetRelatedAsync(int newsId, int categoryId, int count = 4)
        {
            return await _context.News
                .Include(n => n.Category)
                .Where(n => n.IsPublished && n.CategoryId == categoryId && n.Id != newsId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<List<News>> GetByAuthorAsync(string userId)
        {
            return await _context.News
                .Include(n => n.Category)
                .Include(n => n.User)
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }
    }
}