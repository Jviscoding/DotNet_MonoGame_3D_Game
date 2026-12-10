using DotNetEnv;
using MyFirstGame.Config;


public static class Program{
    public static void Main(){

        Env.Load();

        AppConfig.InitializeConnDb();


        using var game = new MyFirstGame.Game1();
        game.Run();


        
    }
}
