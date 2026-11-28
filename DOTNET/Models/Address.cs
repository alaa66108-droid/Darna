using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Darana.Models;

[Table("Address")]
public class Address
{
    [Key, Column("addressID")] public int AddressID { get; set; }
    [Column("homeOwnerID")] public int HomeOwnerID { get; set; }
    [Column("street")] public string Street { get; set; } = "";
    [Column("district")] public string District { get; set; } = "";
    [Column("city")] public string City { get; set; } = "";
    [Column("region")] public string Region { get; set; } = "";
    [Column("postalCode")] public string PostalCode { get; set; } = "";

    public HomeOwner? Owner { get; set; }

    
}
