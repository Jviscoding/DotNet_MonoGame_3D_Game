

namespace MyFirstGame.Services;

using System;
using System.Net.Http;
using System.Threading.Tasks;
using MyFirstGame.Config;



public class SupabaseService
{
    
    private readonly HttpClient _httpClient;


    public SupabaseService()
    {
        _httpClient = new()
        {
            BaseAddress = new Uri(
                    $"{AppConfig.SupabaseUrl}/rest/v1"
                )
        };

        _httpClient.DefaultRequestHeaders.Add("apikey",AppConfig.SupabaseKey);

            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {AppConfig.SupabaseKey}");
        
    }
    public async Task TestConnection()
{
    try
    {
        var response = await _httpClient.GetAsync(
            "https://dlumlzyyxpybtjhvlxep.supabase.co/auth/v1/health"
        );

        Console.WriteLine($"Status: {response.StatusCode}");

        string result = await response.Content.ReadAsStringAsync();

        Console.WriteLine(result);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Connection error: {ex.Message}");
    }
}






}

