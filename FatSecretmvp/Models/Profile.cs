using SQLite;

namespace FatSecretmvp.Models;

[Table("profiles")]
public class Profile
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public DateTime? BirthDate { get; set; }
    public string? Sex { get; set; }
    public double? HeightCm { get; set; }
    public double? CurrentWeightKg { get; set; }
    public double? GoalWeightKg { get; set; }
    public string ActivityLevel { get; set; } = "moderate";
    public string GoalType { get; set; } = "maintain";

}

