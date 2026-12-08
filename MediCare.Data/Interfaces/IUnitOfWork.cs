
using System.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCare.Data.Interfaces
{
    public interface IUnitOfWork
    {
        IGenericRepository<T> Repository<T>()
            where T : class;

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);

        Task<IDbContextTransaction> BeginTransactionAsync(
            IsolationLevel isolationLevel = IsolationLevel.Serializable,
            CancellationToken cancellationToken = default);
    }
}
