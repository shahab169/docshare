namespace DocShare.Application.Exceptions;

/// <summary>The document is in a state that doesn't allow this change right now. Returned as 409.</summary>
public class ConflictException : Exception
{
    public const string OutdatedMessage = "This document changed since you opened it. Reload it to get the latest version.";

    public ConflictException(string message) : base(message)
    {
    }
}
