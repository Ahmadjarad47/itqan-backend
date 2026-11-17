using Erp101.Domain.Common;

namespace Erp101.Domain.UnitTests.Common;

public sealed class ResultTests
{
    private static readonly Error SomeError = Error.NotFound("Thing.NotFound", "غير موجود");

    [Fact]
    public void Success_carries_no_error()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_carries_its_error()
    {
        Result result = SomeError;

        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, result.Error);
    }

    [Fact]
    public void Value_of_a_failure_cannot_be_read()
    {
        Result<int> result = SomeError;

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Value_converts_implicitly_to_success()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_without_error_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
    }

    [Fact]
    public void Stale_version_is_a_precondition_failure_with_an_arabic_message()
    {
        Assert.Equal(ErrorType.PreconditionFailed, Error.StaleVersion.Type);
        Assert.Contains("مستخدم آخر", Error.StaleVersion.Description, StringComparison.Ordinal);
    }
}
