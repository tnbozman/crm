namespace Crm.SharedKernel.Errors;

/// <summary>
/// Thrown by a service when the change conflicts with the record as it is now: it changed since the caller read it
/// (optimistic concurrency), or the change is not allowed in its current state. The exception handler turns it into a 409.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException()
    {
    }

    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
