namespace MediCare.Web.ViewModels;

/// Serialized to JSON for wwwroot/js/locator.js (System.Text.Json camelCase: id, name, address, lat, lng, open, close, h24, days, closedDays, specialties).
public class BranchViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public double Lat { get; set; }
    public double Lng { get; set; }
    public double? Open { get; set; }          // opening hour in Cairo time, e.g. 9 or 9.5
    public double? Close { get; set; }         // closing hour in Cairo time
    public bool H24 { get; set; }
    public string Days { get; set; } = "";     // label only, e.g. "Sat–Thu"
    public int[] ClosedDays { get; set; } = Array.Empty<int>();   // JS getDay(): 0 = Sunday ... 5 = Friday
    public string[] Specialties { get; set; } = Array.Empty<string>();
}
