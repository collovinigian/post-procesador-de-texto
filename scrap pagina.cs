using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.IO;

namespace AdvancedApiScraper
{
    public record Product(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("price")] decimal Price,
        [property: JsonPropertyName("stock")] int Stock
    );

    public record ApiResponse(
        [property: JsonPropertyName("products")] List<Product> Products,
        [property: JsonPropertyName("total")] int Total,
        [property: JsonPropertyName("skip")] int Skip,
        [property: JsonPropertyName("limit")] int Limit
    );

    class Program
    {
        private static readonly HttpClient _client = new();

        static async Task Main(string[] args)
        {
            Console.WriteLine("Iniciando extracción asíncrona con paginación...");
            
            int limit = 10;
            int skip = 0;
            int totalItems = int.MaxValue;
            var allProducts = new List<Product>();

            // Bucle de paginación
            while (skip < totalItems)
            {
                string targetUrl = $"https://dummyjson.com/products?limit={limit}&skip={skip}";
                Console.WriteLine($"Extrayendo página: {targetUrl}");

                var responseData = await FetchDataWithRetryAsync(targetUrl, maxRetries: 3);

                if (responseData != null && responseData.Products.Count > 0)
                {
                    allProducts.AddRange(responseData.Products);
                    totalItems = responseData.Total; 
                    skip += limit;
                }
                else
                {
                    break; 
                }

                await Task.Delay(500);
            }

            // archivo JSON
            string jsonOutput = JsonSerializer.Serialize(allProducts, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync("scraped_products.json", jsonOutput);

            Console.WriteLine($"\nScraping completado. {allProducts.Count} productos guardados en 'scraped_products.json'.");
        }

        // reintentos 
        static async Task<ApiResponse?> FetchDataWithRetryAsync(string url, int maxRetries)
        {
            for (int i = 0; i < maxRetries; i++)
            {
                try
                {
                    var response = await _client.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    string jsonContent = await response.Content.ReadAsStringAsync();
                    return JsonSerializer.Deserialize<ApiResponse>(jsonContent);
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"[Intento {i + 1}/{maxRetries}] Error de red: {ex.Message}");
                    if (i == maxRetries - 1) throw; 
                    await Task.Delay(1000 * (i + 1)); 
                }
            }
            return null;
        }
    }
}