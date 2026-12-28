using Monitoring.Api.Features.Inspections;

namespace Monitoring.Data.Tests;

public class InspectionValidatorTests
{
    [Theory]
    [InlineData("InProgress", "Passed")]
    [InlineData("Completed", "Failed")]
    [InlineData("Completed", "NotChecked")]
    public void ValidStatusesAreAccepted(string status, string result)
    {
        var request = CreateRequest(status, result, DateTime.UtcNow.AddMinutes(-1));

        var errors = InspectionValidator.Validate(request);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("Unknown", "Passed", "status")]
    [InlineData("Completed", "Unknown", "checks")]
    [InlineData("completed", "Passed", "status")]
    [InlineData("Completed", "passed", "checks")]
    public void UnsupportedStatusesAreRejected(string status, string result, string field)
    {
        var request = CreateRequest(status, result, DateTime.UtcNow.AddMinutes(-1));

        var errors = InspectionValidator.Validate(request);

        Assert.Contains(field, errors.Keys);
    }

    [Fact]
    public void FutureInspectionIsRejected()
    {
        var request = CreateRequest("Completed", "Passed", DateTime.UtcNow.AddDays(1));

        var errors = InspectionValidator.Validate(request);

        Assert.Contains("inspectedAtUtc", errors.Keys);
    }

    private static CreateInspection CreateRequest(string status, string result, DateTime time)
    {
        return new CreateInspection(
            1,
            1,
            time,
            status,
            null,
            [new InspectionCheckInput("Safety", result, null)],
            []
        );
    }
}
