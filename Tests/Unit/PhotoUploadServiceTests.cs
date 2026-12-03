using DiveMarketplace.Services;

namespace DiveMarketplace.Tests.Unit;

public sealed class PhotoUploadServiceTests
{
    [Fact]
    public async Task ReadAsyncAcceptsPngSignature()
    {
        byte[] content = [137,80,78,71,13,10,26,10,0,0,0,0,1,2,3];
        var result = await new PhotoUploadService().ReadAsync(new MemoryStream(content), content.Length);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal(content, result.ImageData);
    }

    [Fact]
    public async Task ReadAsyncRejectsHeaderThatDoesNotMatchAllowedContent()
    {
        byte[] content = "not-an-image-file"u8.ToArray();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new PhotoUploadService().ReadAsync(new MemoryStream(content), content.Length));
    }

    [Fact]
    public async Task ReadAsyncRejectsDeclaredFileLargerThanFiveMegabytes()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new PhotoUploadService().ReadAsync(Stream.Null, PhotoUploadService.MaximumBytes + 1L));
    }
}
