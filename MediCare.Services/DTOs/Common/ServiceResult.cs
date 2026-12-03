
namespace MediCare.Services.DTOs.Common
{
    public class ServiceResult<T>
    {
        public bool IsSuccess { get; private init; }

        public string Message { get; private init; }
            = string.Empty;

        public T? Data { get; private init; }

        public IReadOnlyList<string> Errors { get; private init; }
            = Array.Empty<string>();

        // Successful Result
        public static ServiceResult<T> Success(
            T data,
            string message = "Operation completed successfully.")
        {
            return new ServiceResult<T>
            {
                IsSuccess = true,
                Message = message,
                Data = data
            };
        }

        // Failed Result
        public static ServiceResult<T> Failure(
            string message,
            IEnumerable<string>? errors = null)
        {
            return new ServiceResult<T>
            {
                IsSuccess = false,
                Message = message,
                Errors = errors?.ToList()
                    ?? new List<string>()
            };
        }
    }
}
