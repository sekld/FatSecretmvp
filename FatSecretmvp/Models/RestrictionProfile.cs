using SQLite;

namespace FatSecretmvp.Models;
[Table("restriction_profiles")]
public class RestrictionProfile
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string AllergiesJson { get; set; } = "[]";
    public string IntolerancesJson { get; set; } = "[]";
    public string DietType { get; set; } = "none";
    public string ExcludeProductsJson { get; set; } = "[]";
    public string PreferredProductsJson { get; set; } = "[]";
    public string DislikedProductsJson { get; set; } = "[]";
}