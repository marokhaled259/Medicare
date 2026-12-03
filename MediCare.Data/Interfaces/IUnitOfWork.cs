
namespace MediCare.Data.Interfaces
{
    public interface IUnitOfWork
    {
        // Get Generic Repository
        IGenericRepository<T> Repository<T>()
            where T : class;

        // Save All Changes
        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default);
    }
}
