using SQLite;

namespace FatSecretmvp.Models;

[Table("diary_entries")]
public class DiaryEntry
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ProductId { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public string MealType { get; set; } = "breakfast";
    public double Grams { get; set; }
    public double Calories { get; set; }
    public double Protein { get; set; }
    public double Fat { get; set; }
    public double Carbs { get; set; }
}
