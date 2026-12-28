using Monitoring.Api.Features.Auth;

namespace Monitoring.Data.Tests;

public class AuthenticationRulesTests
{
    [Theory]
    [InlineData("Administrator", true)]
    [InlineData("Inspector", true)]
    [InlineData("Operator", true)]
    [InlineData("administrator", false)]
    [InlineData("", false)]
    public void RolesUseTheApprovedVocabulary(string role, bool expected)
    {
        Assert.Equal(expected, AuthRoles.IsValid(role));
    }

    [Fact]
    public void RepeatedFailedAttemptsAreLimitedForTheSameAccount()
    {
        var limiter = new LoginAttemptLimiter();
        for (var index = 0; index < 5; index++)
        {
            Assert.True(limiter.TryReserve("192.0.2.1", "user", out _, out _));
        }

        var allowed = limiter.TryReserve("192.0.2.1", "user", out var retryAfter, out _);

        Assert.False(allowed);
        Assert.True(retryAfter > 0);
        Assert.True(limiter.TryReserve("192.0.2.1", "other", out _, out _));
    }

    [Fact]
    public void SuccessfulAttemptDoesNotConsumeTheFailureBudget()
    {
        var limiter = new LoginAttemptLimiter();
        for (var index = 0; index < 10; index++)
        {
            Assert.True(limiter.TryReserve("192.0.2.1", "user", out _, out var attempt));
            limiter.ReleaseSuccessful(Assert.IsType<LoginAttemptLimiter.Attempt>(attempt));
        }
    }
}
