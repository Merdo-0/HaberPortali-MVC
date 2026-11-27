using System.Linq.Expressions;

namespace HaberPortali.Repositories
{
    public interface IRepository<T> where T : class
    {
        List<T> GetAll(params Expression<Func<T, object>>[] includes);
        T? GetById(int id);
        T? GetFirstOrDefault(Expression<Func<T, bool>> filter);
        void Add(T entity);
        void Update(T entity);
        void Delete(T entity);
        void Save();
    }
}