using SQLite;

namespace FatSecretmvp.Models;

[Table("weight_entries")]
public class WeightEntry
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public DateTime Date { get; set; } = DateTime.Today;

    public double WeightKg { get; set; }
}
