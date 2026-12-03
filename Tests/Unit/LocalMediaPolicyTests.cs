using DiveMarketplace.Models;

namespace DiveMarketplace.Tests.Unit;

public sealed class LocalMediaPolicyTests
{
    [Theory]
    [InlineData("/Photos/Image/42")]
    [InlineData("/images/logo.svg")]
    public void GetSafePathAcceptsRootRelativeLocalPath(string path) =>
        Assert.Equal(path, LocalMediaPolicy.GetSafePath(path));

    [Theory]
    [InlineData("https://example.com/image.jpg")]
    [InlineData("//example.com/image.jpg")]
    [InlineData("relative/image.jpg")]
    [InlineData("/images\\image.jpg")]
    [InlineData("")]
    public void GetSafePathRejectsExternalOrMalformedPath(string path) =>
        Assert.Null(LocalMediaPolicy.GetSafePath(path));
}
