using SQLite;

namespace FatSecretmvp.Models;

[Table("products")]
public class Product
{
    [PrimaryKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string Name { get; set; } = "";
    public string? Brand { get; set; }

    public double Kcal100 { get; set; }
    public double Protein100 { get; set; }
    public double Fat100 { get; set; }
    public double Carbs100 { get; set; }

    public double? Fiber100 { get; set; }
    public string ServingsJson { get; set; } = "[]";
    public string? Barcode { get; set; }
    public string Source { get; set; } = "own";
    public string TagsJson { get; set; } = "[]";
    public bool IsFavorite { get; set; }
    public DateTime? CatalogDate { get; set; }
    public string? ImagePath {  get; set; }
}