using CashFlow.Common.Domain;

namespace CashFlow.Common.Application.Exceptions;

public sealed class CashFlowException : Exception
{
    public CashFlowException(string requestName, Error? error = default, Exception? innerException = default)
        : base("Application exception", innerException)
    {
        RequestName = requestName;
        Error = error;
    }

    public string RequestName { get; }

    public Error? Error { get; }
}
