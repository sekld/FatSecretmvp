using SQLite;
using FatSecretmvp.Models;
using System.IO;

namespace FatSecretmvp.Data.Repositories;

public class DatabaseService
{
    public async Task AddFavoriteRecipeAsync(FavoriteRecipe recipe)
    {
        await _database.InsertOrReplaceAsync(recipe);
    }
    public async Task UpdateFavoriteRecipeAsync(FavoriteRecipe recipe)
    {
        await _database.UpdateAsync(recipe);
    }
    public async Task<List<FavoriteRecipe>> GetFavoriteRecipesAsync()
    {
        return await _database.Table<FavoriteRecipe>()
           .ToListAsync();
    }
    public async Task DeleteFavoriteRecipeAsync(string id)
    {
        await _database.DeleteAsync<FavoriteRecipe>(id);
    }
    private readonly SQLiteAsyncConnection _database;

    public DatabaseService()
    {
        // Постоянная папка приложения пользователя
        string folder = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);

        string databaseFolder = Path.Combine(folder, "FatSecretmvp");

        Directory.CreateDirectory(databaseFolder);

        // Путь к основной базе данных
        string databasePath = Path.Combine(databaseFolder, "food.db");

        // База данных, которую мы положили рядом с приложением
        string bundledDatabasePath = Path.Combine(
            AppContext.BaseDirectory,
            "Database",
            "food.db");

        // Если базы ещё нет, копируем её из папки приложения
        if (!File.Exists(databasePath))
        {
            if (File.Exists(bundledDatabasePath))
            {
                File.Copy(
                    bundledDatabasePath,
                    databasePath,
                    overwrite: false);
            }
        }

        // Подключаем SQLite к постоянной базе
        _database = new SQLiteAsyncConnection(databasePath);
    }

    public async Task InitializeAsync()
    {
        await _database.CreateTableAsync<Product>();
        try
        {
            await _database.ExecuteAsync(
                "ALTER TABLE products ADD COLUMN ImagePath TEXT NULL");
        }
        catch (SQLite.SQLiteException ex)
        {
            if (!ex.Message.Contains(
                "duplicate column name",
                StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
        await _database.CreateTableAsync<Profile>();
        await _database.CreateTableAsync<RestrictionProfile>();
        await _database.CreateTableAsync<DayLog>();
        await _database.CreateTableAsync<Recipe>();
        await _database.CreateTableAsync<DiaryEntry>();
        await _database.CreateTableAsync<FavoriteRecipe>();
        await _database.CreateTableAsync<WaterEntry>();
        await _database.CreateTableAsync<WeightEntry>();
        await _database.CreateTableAsync<WeeklyMealPlanEntry>();
    }
    public async Task AddProductAsync(Product product)
    {
        await _database.InsertAsync(product);
    }
    public async Task<Product> GetOrAddProductAsync(Product product)
    {
        var products = await _database.Table<Product>().ToListAsync();
        Product? existing = products.FirstOrDefault(p =>
        string.Equals(p.Name.Trim(), product.Name.Trim(),
            StringComparison.OrdinalIgnoreCase) &&
        string.Equals(p.Brand?.Trim() ?? "", product.Brand?.Trim() ?? "",
            StringComparison.OrdinalIgnoreCase));
        if (existing != null)
            return existing;
        await _database.InsertAsync(product);
        return product;
    }

    public async Task<List<Product>> GetProductsAsync()
    {
        return await _database.Table<Product>().ToListAsync();
    }
    public async Task<Product?> GetProductByIdAsync(string id)
    {
        return await _database.FindAsync<Product>(id);
    }
    public async Task<List<Product>> GetProductsByDateAsync(DateTime date)
    {
        List<Product> allProducts =
            await _database.Table<Product>().ToListAsync();

        return allProducts
            .Where(p => p.CatalogDate.HasValue &&
                        p.CatalogDate.Value.Date == date.Date)
            .ToList();
    }
    public async Task<List<Product>> SearchProductsByDateAsync(
    string search,
    DateTime date)
    {
        // Ищем по всей базе, а не только по выбранному дню
        List<Product> allProducts =
            await _database.Table<Product>().ToListAsync();

        return allProducts
            .Where(p =>
                p.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(p.Brand) &&
                 p.Brand.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
    public async Task<List<Product>> SearchProductsAsyns(string search)
    {
        return await _database.Table<Product>()
            .Where(p => p.Name.Contains(search))
            .ToListAsync();
    }
    public async Task DeleteProductsAsync(string id)
    {
        await _database.DeleteAsync<Product>(id);
    }
    public async Task<List<Product>> SearchProductsAsync(string search)
    {
        return await _database.Table<Product>()
            .Where(p => p.Name.Contains(search))
            .ToListAsync();
    }
    public async Task DeleteProductAsync(string id)
    {
        await _database.DeleteAsync<Product>(id);
    }
    public async Task UpdateProductAsync(Product product)
    {
        await _database.UpdateAsync(product);
    }
    public async Task AddDiaryEntryAsync(DiaryEntry entry)
    {
        await _database.InsertAsync(entry);
    }
    public async Task<List<DiaryEntry>> GetDiaryEntriesByDateAsync(DateTime date)
    {
        DateTime selectedDate = date.Date;

        List<DiaryEntry> allEntries =
            await _database.Table<DiaryEntry>().ToListAsync();

        return allEntries
            .Where(entry => entry.Date.Date == selectedDate)
            .ToList();
    }

    public async Task DeleteDiaryEntryAsync(string id)
    {
        await _database.DeleteAsync<DiaryEntry>(id);
    }

    public async Task AddRecipeAsync(Recipe recipe)
    {
        await _database.InsertAsync(recipe);
    }

    public async Task<List<Recipe>> GetRecipesAsync()
    {
        return await _database.Table<Recipe>().ToListAsync();
    }

    public async Task<List<Recipe>> SearchRecipesAsync(string search)
    {
        return await _database.Table<Recipe>()
            .Where(r => r.Name.Contains(search))
            .ToListAsync();
    }

    public async Task UpdateRecipeAsync(Recipe recipe)
    {
        await _database.UpdateAsync(recipe);
    }

    public async Task DeleteRecipeAsync(string id)
    {
        await _database.DeleteAsync<Recipe>(id);
    }
    public async Task<Profile?> GetProfileAsync()
    {
        return await _database.Table<Profile>().FirstOrDefaultAsync();
    }
    public async Task SaveProfileAsync(Profile profile)
    {
        Profile? existing = await GetProfileAsync();
        if (existing == null)
            await _database.InsertAsync(profile);
        else
        {
            profile.Id = existing.Id;
            await _database.UpdateAsync(profile);
        }
    }
    public async Task<RestrictionProfile?> GetRestrictionProfileAsync()
    {
        return await _database.Table<RestrictionProfile>()
            .FirstOrDefaultAsync();
    }

    public async Task SaveRestrictionProfileAsync(RestrictionProfile profile)
    {
        var existing = await _database.Table<RestrictionProfile>()
            .FirstOrDefaultAsync();

        if (existing == null)
        {
            await _database.InsertAsync(profile);
        }
        else
        {
            profile.Id = existing.Id;
            await _database.UpdateAsync(profile);
        }
    }
    public async Task AddWaterEntryAsync(WaterEntry entry)
    {
        await _database.InsertAsync(entry);
    }

    public async Task<List<WaterEntry>> GetWaterEntriesByDateAsync(DateTime date)
    {
        List<WaterEntry> entries =
            await _database.Table<WaterEntry>().ToListAsync();

        return entries
            .Where(e => e.Date.Date == date.Date)
            .OrderByDescending(e => e.Date)
            .ToList();
    }

    public async Task<int> GetWaterTotalByDateAsync(DateTime date)
    {
        List<WaterEntry> entries =
            await GetWaterEntriesByDateAsync(date);

        return entries.Sum(e => e.Milliliters);
    }

    public async Task DeleteWaterEntryAsync(string id)
    {
        await _database.DeleteAsync<WaterEntry>(id);
    }
    public async Task AddWeightEntryAsync(WeightEntry entry)
    {
        await _database.InsertAsync(entry);
    }

    public async Task<List<WeightEntry>> GetWeightEntriesAsync()
    {
        List<WeightEntry> entries =
            await _database.Table<WeightEntry>().ToListAsync();

        return entries
            .OrderBy(e => e.Date)
            .ToList();
    }
    public async Task DeleteWeightEntryAsync(string id)
    {
        await _database.DeleteAsync<WeightEntry>(id);
    }

    // Сохранение блюда в недельном меню
    public async Task SaveWeeklyMealPlanEntryAsync(
        WeeklyMealPlanEntry entry)
    {
        await _database.InsertOrReplaceAsync(entry);
    }

    // Получение меню за выбранную неделю
    public async Task<List<WeeklyMealPlanEntry>>
        GetWeeklyMealPlanEntriesAsync(DateTime weekStart)
    {
        DateTime start = weekStart.Date;
        DateTime end = start.AddDays(7);

        List<WeeklyMealPlanEntry> entries =
            await _database.Table<WeeklyMealPlanEntry>().ToListAsync();

        return entries
            .Where(e => e.Date.Date >= start && e.Date.Date < end)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Category)
            .ToList();
    }

    // Получение меню за конкретный день
    public async Task<List<WeeklyMealPlanEntry>>
        GetWeeklyMealPlanByDateAsync(DateTime date)
    {
        List<WeeklyMealPlanEntry> entries =
            await _database.Table<WeeklyMealPlanEntry>().ToListAsync();

        return entries
            .Where(e => e.Date.Date == date.Date)
            .ToList();
    }

    // Удаление блюда из недельного меню
    public async Task DeleteWeeklyMealPlanEntryAsync(string id)
    {
        await _database.DeleteAsync<WeeklyMealPlanEntry>(id);
    }

    // Удаление всего меню за выбранный день
    public async Task DeleteWeeklyMealPlanByDateAsync(DateTime date)
    {
        var entries = await GetWeeklyMealPlanByDateAsync(date);

        foreach (var entry in entries)
        {
            await _database.DeleteAsync<WeeklyMealPlanEntry>(entry.Id);
        }
    }

}