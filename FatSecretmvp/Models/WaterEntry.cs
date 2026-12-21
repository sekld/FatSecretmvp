using SQLite;

namespace FatSecretmvp.Models;

[Table("water_entries")]
public class WaterEntry
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public DateTime Date { get; set; } = DateTime.Today;

    public int Milliliters { get; set; }
}
