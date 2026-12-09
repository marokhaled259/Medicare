namespace MediCare.Services.Exceptions;

public abstract class ServiceException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class NotFoundException(string message) : ServiceException(message, 404);
public class ForbiddenException(string message = "You are not allowed to perform this action.") : ServiceException(message, 403);
public class BadRequestException(string message) : ServiceException(message, 400);
public class UnauthorizedException(string message = "Invalid email or password.") : ServiceException(message, 401);
