

namespace FatSecretmvp.Models;

public class GeneratedMealPlan
{
    public DateTime Date { get; set; } = DateTime.Today;

    public double TargetCalories { get; set; }
    public double TargetProtein { get; set; }
    public double TargetFat { get; set; }
    public double TargetCarbs { get; set; }

    public List<GeneratedMealItem> Meals { get; set; } = new();
}

public class GeneratedMealItem
{
    public string RecipeId { get; set; } = "";
    public string Name { get; set; } = "";

    public string MealType { get; set; } = "";

    public double Calories { get; set; }
    public double Protein { get; set; }
    public double Fat { get; set; }
    public double Carbs { get; set; }
}
