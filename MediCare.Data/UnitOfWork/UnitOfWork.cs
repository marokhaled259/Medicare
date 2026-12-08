
using MediCare.Data.Context;
using MediCare.Data.Interfaces;
using MediCare.Data.Repositories;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCare.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        private readonly Dictionary<Type, object> _repositories
            = new Dictionary<Type, object>();

        // Constructor
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get Generic Repository
        public IGenericRepository<T> Repository<T>()
            where T : class
        {
            var type = typeof(T);

            if (!_repositories.ContainsKey(type))
            {
                var repository =
                    new GenericRepository<T>(_context);

                _repositories.Add(type, repository);
            }

            return (IGenericRepository<T>)_repositories[type];
        }

        // Save All Changes
        public async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(
                cancellationToken);

        }

        public async Task<IDbContextTransaction> BeginTransactionAsync(
            IsolationLevel isolationLevel = IsolationLevel.Serializable,
            CancellationToken cancellationToken = default)
        {
            return await _context.Database.BeginTransactionAsync(
                isolationLevel,
                cancellationToken);
        }

    }
}
