namespace DiveMarketplace.Models;

public enum PhotoTarget { Center, Activity }

public class Photo
{
    public int Id { get; set; }
    public string ImageUrl { get; set; } = "";
    public string? DisplayImageUrl => LocalMediaPolicy.GetSafePath(ImageUrl);
    public string? Caption { get; set; }
    public bool IsCover { get; set; }
}
