namespace DID.Application.Exceptions;

public class ApplicationExceptionBase : Exception
{
    public ApplicationExceptionBase(string message) : base(message)
    {
    }
}

public sealed class ValidationException : ApplicationExceptionBase
{
    public ValidationException(IReadOnlyCollection<string> errors) : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public IReadOnlyCollection<string> Errors { get; }
}

public sealed class NotFoundException : ApplicationExceptionBase
{
    public NotFoundException(string message) : base(message)
    {
    }
}

public sealed class ConflictException : ApplicationExceptionBase
{
    public ConflictException(string message) : base(message)
    {
    }
}

public sealed class AuthenticationException : ApplicationExceptionBase
{
    public AuthenticationException() : base("The supplied credentials are invalid.")
    {
    }
}

public sealed class BusinessRuleException : ApplicationExceptionBase
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}
