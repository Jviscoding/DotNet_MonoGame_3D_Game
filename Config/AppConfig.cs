using System;

namespace MyFirstGame.Config;

public static class AppConfig
{
    public static string SupabaseUrl { get; private set; } = "";
    public static string SupabaseKey { get; private set; } = "";
    public static string PhotonAppId { get; private set; } = "";

    public static void InitializeConnDb()
    {
        SupabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL")
            ?? throw new Exception("Missing SUPABASE_URL");

        SupabaseKey = Environment.GetEnvironmentVariable("SUPABASE_KEY")
            ?? throw new Exception("Missing SUPABASE_KEY");

        PhotonAppId = Environment.GetEnvironmentVariable("PHOTON_APP_ID")
            ?? throw new Exception("Missing PHOTON_APP_ID");

        Console.WriteLine($"Supabase URL: {SupabaseUrl}");
        Console.WriteLine($"Supabase Key: {SupabaseKey}");

    }
}