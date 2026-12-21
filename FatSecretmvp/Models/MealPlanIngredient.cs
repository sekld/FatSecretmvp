namespace FatSecretmvp.Models;

public class MealPlanIngredient
{
    public string Name { get; set; } = "";

    public string ProductId { get; set; } = "";

    public double Grams { get; set; }

    public double CaloriesPer100g { get; set; }

    public double ProteinPer100g { get; set; }

    public double FatPer100g { get; set; }

    public double CarbsPer100g { get; set; }

    public bool IsMatched { get; set; }

    public double OriginalAmount { get; set; }

    public string Unit { get; set; } = "";

    public string OriginalMeasure { get; set; } = "";
}