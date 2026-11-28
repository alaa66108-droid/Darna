using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Darana.Models.Concerns;
using Darana.Support;

namespace Darana.Models;

[Table("ServiceProvider")]
public class ServiceProvider : IsActor
{
    public const string GUARD = "provider";

    [Key, Column("serviceProviderID")] public int ServiceProviderID { get; set; }
    [Column("adminID")] public int? AdminID { get; set; }
    [Column("accountStatus")] public string AccountStatus { get; set; } = "Active";
    [Column("whatsappNumber")] public string WhatsappNumber { get; set; } = "";
    [Column("yearsOfExperince")] public int YearsOfExperince { get; set; }
    [Column("socialMediaLink")] public string? SocialMediaLink { get; set; }
    [Column("approvalStatus")] public string ApprovalStatus { get; set; } = "Pending";

    public override int GetKey() => ServiceProviderID;
    public override string GetKeyName() => "serviceProviderID";
    [NotMapped] public override string? AccountStatusValue => AccountStatus;

    public List<ServiceOffering> Offerings { get; set; } = new();

    public List<PortfolioFile> Portfolio { get; set; } = new();

    [NotMapped] public int PortfolioCount { get; set; }

    public List<Subscription> Subscriptions { get; set; } = new();

    public List<ProviderAvailability> Availability { get; set; } = new();

    public Admin? Admin { get; set; }

    [NotMapped] public string Ref => Support.Ref.Provider(ServiceProviderID);

    public bool IsApproved() => ApprovalStatus == "Approved";
}
