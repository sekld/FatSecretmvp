
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace FatSecretmvp.Services.Recipes;

public class TheMealDbService
{
    private readonly HttpClient _httpClient;

    public TheMealDbService()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(
                "https://www.themealdb.com/api/json/v1/1/")
        };
    }

    public async Task<TheMealDbResponse?> SearchMealsAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return null;

        string url = $"search.php?s={Uri.EscapeDataString(query)}";

        HttpResponseMessage response = await _httpClient.GetAsync(url);

        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<TheMealDbResponse>(json);
    }

    public async Task<TheMealDbMeal?> GetMealByIdAsync(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        string url = $"lookup.php?i={Uri.EscapeDataString(id)}";

        HttpResponseMessage response = await _httpClient.GetAsync(url);

        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync();

        TheMealDbResponse? result =
            JsonSerializer.Deserialize<TheMealDbResponse>(json);

        return result?.Meals?.Count > 0
            ? result.Meals[0]
            : null;
    }
}
