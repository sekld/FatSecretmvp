using SQLite;

namespace FatSecretmvp.Models;

[Table("day_logs")]
public class DayLog
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime Date { get; set; } = DateTime.Today;
    public double CaloriesGlobal { get; set; }
    public double ProteinGlobal { get; set; }
    public double FatGlobal { get; set; }
    public double CarbsGlobal { get; set; }
    public double WaterGlobal { get; set; } = 2000;
}
