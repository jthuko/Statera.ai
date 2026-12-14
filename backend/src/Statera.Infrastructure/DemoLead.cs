using System.ComponentModel.DataAnnotations;

namespace Statera.Infrastructure;

public sealed class DemoLead
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime SubmittedUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(16)] public string Status { get; set; } = "New";
    [MaxLength(100)] public string FullName { get; set; } = "";
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(32)] public string Phone { get; set; } = "";
    [MaxLength(150)] public string Facility { get; set; } = "";
    [MaxLength(80)] public string FacilityType { get; set; } = "";
    public int Employees { get; set; }
    [MaxLength(1000)] public string? Message { get; set; }
    [MaxLength(48)] public string? Ref { get; set; }
    [MaxLength(120)] public string? UtmSource { get; set; }
    [MaxLength(120)] public string? UtmMedium { get; set; }
    [MaxLength(120)] public string? UtmCampaign { get; set; }
    [MaxLength(120)] public string? UtmTerm { get; set; }
    [MaxLength(120)] public string? UtmContent { get; set; }
}

