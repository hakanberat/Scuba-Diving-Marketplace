using System.ComponentModel.DataAnnotations;
using DiveMarketplace.Models;
using DiveMarketplace.Services;

namespace DiveMarketplace.ViewModels;

public class PhotoInputViewModel : IValidatableObject
{
    [EnumDataType(typeof(PhotoTarget))] public PhotoTarget Target { get; set; }
    [Range(1, int.MaxValue)] public int ResourceId { get; set; }
    public IFormFile? File { get; set; }
    public List<IFormFile> Files { get; set; } = [];
    public IEnumerable<IFormFile> GetUploads() => File is null ? Files : Files.Prepend(File);
    [StringLength(200)] public string? Caption { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var count=GetUploads().Count();
        if(count==0) yield return new ValidationResult("Choose at least one photo file.");
        if(count>PhotoService.MaximumUploadsPerRequest)
            yield return new ValidationResult($"Select no more than {PhotoService.MaximumUploadsPerRequest} photos at a time.");
    }
}

public class PhotoManagementViewModel
{
    public PhotoInputViewModel Input { get; set; } = new();
    public string Name { get; set; } = "";
    public List<Photo> Photos { get; set; } = [];
}

public class ActivityDetailsViewModel
{
    public DiveActivity Activity { get; set; } = new();
    public List<Photo> Photos { get; set; } = [];
}
