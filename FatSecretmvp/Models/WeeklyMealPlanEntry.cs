using SQLite;

namespace FatSecretmvp.Models;

[Table("weekly_meal_plan_entries")]
public class WeeklyMealPlanEntry
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public DateTime Date { get; set; } = DateTime.Today;

    // Завтрак, Обед, Ужин или Перекус
    public string Category { get; set; } = "";

    // Полный рецепт в формате JSON
    public string MealJson { get; set; } = "";

    // Количество порций
    public double Servings { get; set; } = 1;
}
