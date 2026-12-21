using FatSecretmvp.Models;

namespace FatSecretmvp.Services;

public class NutritionResult
{
    public double Calories { get; set; }
    public double Protein { get; set; }
    public double Fat { get; set; }
    public double Carbs { get; set; }
    public double Bmr { get; set; }
}

public static class NutritionCalculator
{
    public static NutritionResult Calculate(Profile profile)
    {
        if (profile.BirthDate == null ||
            profile.HeightCm == null ||
            profile.CurrentWeightKg == null ||
            string.IsNullOrWhiteSpace(profile.Sex))
        {
            throw new ArgumentException(
                "Недостаточно данных для расчёта нормы.");
        }

        double weight = profile.CurrentWeightKg.Value;
        double height = profile.HeightCm.Value;

        int age = DateTime.Today.Year - profile.BirthDate.Value.Year;

        if (profile.BirthDate.Value.Date > DateTime.Today.AddYears(-age))
            age--;

        if (age <= 0 || weight <= 0 || height <= 0)
            throw new ArgumentException("Проверьте данные профиля.");

        // Формула Миффлина — Сан Жеора
        double bmr = profile.Sex == "male"
            ? 10 * weight + 6.25 * height - 5 * age + 5
            : 10 * weight + 6.25 * height - 5 * age - 161;

        // Коэффициент физической активности
        double activity = profile.ActivityLevel switch
        {
            "low" => 1.2,
            "moderate" => 1.375,
            "high" => 1.55,
            "very_high" => 1.725,
            _ => 1.375
        };

        double calories = bmr * activity;

        // Корректировка под цель
        calories = profile.GoalType switch
        {
            "lose" => calories * 0.85,
            "gain" => calories * 1.10,
            _ => calories
        };

        double proteinMultiplier = profile.GoalType switch
        {
            "gain" => 2.2,
            _ => 2.0
        };

        // Расчёт белков и жиров
        double protein = weight * proteinMultiplier;
        double fatMultiplier = profile.GoalType switch
        {
            "lose" => 0.8,
            "gain" => 1.0,
            _ => 0.9
        };

        double fat = weight * fatMultiplier;

        // Углеводы — оставшиеся калории
        double carbs = (calories - protein * 4 - fat * 9) / 4;

        if (carbs < 0)
            carbs = 0;

        return new NutritionResult
        {
            Bmr = Math.Round(bmr / 10) * 10,
            Calories = Math.Round(calories / 10) * 10,
            Protein = Math.Round(protein / 10) * 10,
            Fat = Math.Round(fat / 10) * 10,
            Carbs = Math.Round(carbs / 10) * 10
        };
    }
}

