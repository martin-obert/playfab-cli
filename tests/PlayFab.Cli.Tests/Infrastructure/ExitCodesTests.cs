using PlayFab.Cli.Infrastructure;
using Xunit;

namespace PlayFab.Cli.Tests.Infrastructure;

public class ExitCodesTests
{
    [Fact]
    public void ExitCodes_HaveExpectedValues()
    {
        Assert.Equal(0, ExitCodes.Success);
        Assert.Equal(1, ExitCodes.Failure);
        Assert.Equal(3, ExitCodes.PartialFailure);
    }

    [Fact]
    public void ExitCodes_AreDistinct()
    {
        var codes = new[] { ExitCodes.Success, ExitCodes.Failure, ExitCodes.PartialFailure };
        Assert.Equal(codes.Length, codes.Distinct().Count());
    }
}
