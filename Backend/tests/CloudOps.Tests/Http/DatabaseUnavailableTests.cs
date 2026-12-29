using System.Data.Common;
using CloudOps.Http;

namespace CloudOps.Tests.Http;

public class DatabaseUnavailableTests
{
    [Fact]
    public void Is_ConnectionStringNotInitialized_ReturnsTrue()
    {
        var exception = new InvalidOperationException("The ConnectionString property has not been initialized.");

        Assert.True(DatabaseUnavailable.Is(exception));
    }

    [Fact]
    public void Is_TimeoutException_ReturnsTrue()
    {
        Assert.True(DatabaseUnavailable.Is(new TimeoutException("The wait operation timed out.")));
    }

    [Fact]
    public void Is_GenericDbException_ReturnsFalse()
    {
        Assert.False(DatabaseUnavailable.Is(new FakeDbException("Violation of UNIQUE KEY constraint.")));
    }

    [Fact]
    public void Is_UnrelatedInvalidOperationException_ReturnsFalse()
    {
        Assert.False(DatabaseUnavailable.Is(new InvalidOperationException("boom")));
    }

    [Fact]
    public void Is_WrappedTimeoutException_ReturnsTrue()
    {
        var exception = new InvalidOperationException(
            "An exception occurred while saving.",
            new TimeoutException("Execution Timeout Expired."));

        Assert.True(DatabaseUnavailable.Is(exception));
    }

    private sealed class FakeDbException : DbException
    {
        public FakeDbException(string message)
            : base(message)
        {
        }
    }
}
