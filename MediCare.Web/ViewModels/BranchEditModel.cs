using System.ComponentModel.DataAnnotations;
namespace MediCare.Web.ViewModels;
public class BranchEditModel
{
    public int BranchId { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [Required, StringLength(250)] public string Address { get; set; } = "";
    [Required, StringLength(100)] public string City { get; set; } = "";
    [Required, Range(-90, 90)] public double? Latitude { get; set; }
    [Required, Range(-180, 180)] public double? Longitude { get; set; }
    public TimeOnly? OpeningTime { get; set; }
    public TimeOnly? ClosingTime { get; set; }
    public bool Is24Hours { get; set; }
    [StringLength(30), Phone] public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public int[] ClosedDayNumbers { get; set; } = [];
    public int[] SpecializationIds { get; set; } = [];
}