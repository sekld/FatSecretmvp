using SQLite;

namespace FatSecretmvp.Models;

[Table("recipes")]
public class Recipe
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public string ItemsJson { get; set; } = "[]";
    public double TotalGrams { get; set; }
    public int ServingsCount { get; set; } = 1;
}