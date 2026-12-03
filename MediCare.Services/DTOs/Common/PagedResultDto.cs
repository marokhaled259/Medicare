
namespace MediCare.Services.DTOs.Common
{
    public class PagedResultDto<T>
    {
        public IReadOnlyList<T> Items { get; init; }
            = Array.Empty<T>();

        public int PageNumber { get; init; } = 1;

        public int PageSize { get; init; } = 10;

        public int TotalCount { get; init; }

        public int TotalPages =>
            PageSize > 0
                ? (int)Math.Ceiling(
                    (double)TotalCount / PageSize)
                : 0;

        public bool HasPreviousPage =>
            PageNumber > 1;

        public bool HasNextPage =>
            PageNumber < TotalPages;
    }
}
