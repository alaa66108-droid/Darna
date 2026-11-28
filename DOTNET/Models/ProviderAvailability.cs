using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Darana.Models;

[Table("ProviderAvailability")]
public class ProviderAvailability
{
    public static readonly Dictionary<int, string> DAYS = new()
    {
        [0] = "الأحد", [1] = "الإثنين", [2] = "الثلاثاء", [3] = "الأربعاء", [4] = "الخميس", [5] = "الجمعة", [6] = "السبت",
    };

    public const int SLOT_MINUTES = 60;

    [Key, Column("availabilityID")] public int AvailabilityID { get; set; }
    [Column("serviceProviderID")] public int ServiceProviderID { get; set; }
    [Column("dayOfWeek")] public byte DayOfWeek { get; set; }
    [Column("startTime")] public TimeSpan StartTime { get; set; }
    [Column("endTime")] public TimeSpan EndTime { get; set; }

    public ServiceProvider? Provider { get; set; }

    [NotMapped] public string StartHm => StartTime.ToString(@"hh\:mm");

    [NotMapped] public string EndHm => EndTime.ToString(@"hh\:mm");
}
