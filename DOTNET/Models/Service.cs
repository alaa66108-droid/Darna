using Darana.Support;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Darana.Data;

namespace Darana.Models;

[Table("Service")]
public class Service
{
    public static readonly Dictionary<string, (string Label, string Desc, string Image)> GROUPS = new()
    {
        ["build"] = ("أعمال البناء", "من الأساسات حتى اكتمال البنية والتمديدات.", "im-arch"),
        ["finish"] = ("أعمال التشطيبات", "اللمسات الأخيرة اللي تحوّل البناء إلى بيت.", "im-paint"),
    };

    public static readonly Dictionary<int, string> GROUP_OF = new() { [1] = "build", [6] = "build", [7] = "build", [8] = "build", [10] = "finish", [9] = "finish", [13] = "finish" };

    public static readonly int[] ORDER = { 1, 6, 7, 8, 10, 9, 13 };

    public static readonly int[] MAINTENANCE = { 6, 7, 8 };

    public static readonly Dictionary<int, string> PHASES = new()
    {
        [1] = "الأساسات", [2] = "التمديدات", [3] = "التشطيب", [4] = "اللمسات النهائية",
    };

    public static readonly Dictionary<int, int> PHASE_OF = new() { [1] = 1, [6] = 2, [7] = 2, [8] = 2, [10] = 3, [9] = 3, [13] = 4 };

    public static readonly Dictionary<int, string> IMAGES = new() { [1] = "im-arch", [6] = "im-int", [7] = "im-int", [8] = "im-int", [9] = "im-paint", [10] = "im-paint", [13] = "im-kitchen" };

    [Key, Column("serviceID")] public int ServiceID { get; set; }
    [Column("adminID")] public int AdminID { get; set; }
    [Column("serviceName")] public string ServiceName { get; set; } = "";
    [Column("description")] public string Description { get; set; } = "";
    [Column("iconClass")] public string IconClass { get; set; } = "bi-tools";
    [Column("isActive")] public bool IsActive { get; set; } = true;

    public static string Image(int? serviceID) => serviceID != null && IMAGES.TryGetValue(serviceID.Value, out var i) ? i : "im-paint";

    public static List<int> IdsOfPhase(int phase) => PHASE_OF.Where(p => p.Value == phase).Select(p => p.Key).ToList();

    public static List<Service> Ordered(AppDbContext db, bool activeOnly = true)
    {
        var q = db.Services.AsQueryable();
        if (activeOnly) q = q.Where(s => s.IsActive);
        return q.ToList().OrderBy(s => Array.IndexOf(ORDER, s.ServiceID) is var i && i >= 0 ? i : 99).ThenBy(s => s.ServiceID).ToList();
    }

    public List<ServiceOffering> Offerings { get; set; } = new();

    [NotMapped] public int OfferingsCount { get; set; }

    [NotMapped] public string Group => GROUP_OF.TryGetValue(ServiceID, out var g) ? g : "finish";

    [NotMapped] public string CategoryLabel => Lang.T(GROUPS[Group].Label);

    [NotMapped] public int Phase => PHASE_OF.TryGetValue(ServiceID, out var p) ? p : 3;
}
