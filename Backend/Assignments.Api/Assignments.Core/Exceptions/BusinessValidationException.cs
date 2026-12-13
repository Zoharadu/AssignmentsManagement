namespace Assignments.Core.Exceptions;

public sealed class BusinessValidationException : Exception
{
    public BusinessValidationException(string message)
        : base(message)
    {
    }
}
