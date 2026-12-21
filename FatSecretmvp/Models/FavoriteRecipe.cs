
using SQLite;

namespace FatSecretmvp.Models;

[Table("favorite_recipes")]
public class FavoriteRecipe
{
    // ID рецепта из TheMealDB
    [PrimaryKey]
    public string Id { get; set; } = "";

    // Название рецепта
    public string Name { get; set; } = "";

    // Ссылка на фотографию
    public string ImageUrl { get; set; } = "";

    // Полные данные рецепта в формате JSON
    public string MealJson { get; set; } = "";

}
