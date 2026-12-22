using HaberPortali.Data;
using HaberPortali.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Repositories
{
    public class ToDoRepository : GenericRepository<ToDo>
    {
        public ToDoRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<ToDo>> GetAllWithUserAsync()
        {
            return await _context.ToDos
                .Include(t => t.User)
                .OrderBy(t => t.IsCompleted)
                .ThenBy(t => t.DueDate == null)
                .ThenBy(t => t.DueDate)
                .ThenByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<int> GetPendingCountAsync()
        {
            return await CountAsync(t => !t.IsCompleted);
        }
    }
}