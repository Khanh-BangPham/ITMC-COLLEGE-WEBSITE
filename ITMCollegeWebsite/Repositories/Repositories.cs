using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using ITMCollegeWebsite.Data;
using ITMCollegeWebsite.Models;
using Microsoft.EntityFrameworkCore;

namespace ITMCollegeWebsite.Repositories
{
    public interface IGenericRepository<TEntity> where TEntity : BaseEntity
    {
        Task<TEntity?> GetByIdAsync(Guid id);
        Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null);
        Task AddAsync(TEntity entity);
        Task UpdateAsync(TEntity entity);
        Task DeleteAsync(TEntity entity);
    }

    public class EfRepository<TEntity> : IGenericRepository<TEntity> where TEntity : BaseEntity
    {
        private readonly AppDbContext _db;
        public EfRepository(AppDbContext db) { _db = db; }

        public async Task<TEntity?> GetByIdAsync(Guid id) => await _db.Set<TEntity>().FirstOrDefaultAsync(e => e.Id == id);

        public async Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>>? predicate = null)
        {
            IQueryable<TEntity> q = _db.Set<TEntity>();
            if (predicate != null) q = q.Where(predicate);
            return await q.AsNoTracking().ToListAsync();
        }

        public async Task AddAsync(TEntity entity)
        {
            await _db.Set<TEntity>().AddAsync(entity);
            await _db.SaveChangesAsync();
        }

        public async Task UpdateAsync(TEntity entity)
        {
            _db.Set<TEntity>().Update(entity);
            entity.UpdatedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(TEntity entity)
        {
            _db.Set<TEntity>().Remove(entity);
            await _db.SaveChangesAsync();
        }
    }
}


