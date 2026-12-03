using DiveMarketplace.ViewModels;

namespace DiveMarketplace.Tests.Unit;

public sealed class MapViewModelTests
{
    [Fact]
    public void GoogleLinkAllowsGoogleHttpsLink()
    {
        var model = new MapViewModel { Location = "https://maps.google.com/?q=36.1,29.2" };
        Assert.NotNull(model.GoogleLink);
        Assert.Equal("36.1,29.2", model.EmbedQuery);
    }

    [Theory]
    [InlineData("http://google.com/maps")]
    [InlineData("https://google.com.example.org/maps")]
    [InlineData("javascript:alert(1)")]
    public void GoogleLinkRejectsUntrustedLink(string link) =>
        Assert.Null(new MapViewModel { Location = link }.GoogleLink);
}
