
using System;
using System.Threading.Tasks;
using Gum;
using Gum.Forms.Controls;
using Gum.Forms.DefaultVisuals.V3;
using Gum.Wireframe;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MyFirstGame.Networking;
using MyFirstGame.Services;
using MyFirstGame.UI.Components;

namespace MyFirstGame;

public class Game1 : Game {
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    private SupabaseService _supabase;

    private PhotonManager _photon;
    private SpriteFont _font;
    private Texture2D pixel;
    private Texture2D _pixel;
    private GumService GumUI => GumService.Default;

    private CustomTextBox textBox;
    public Game1() {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 144.0);

        _supabase = new();
    }

    protected override void Initialize() {
        // TODO: Add your initialization logic here
        GumUI.Initialize(this, Gum.Forms.DefaultVisualsVersion.V3);

        base.Initialize();

    }

    private async Task InitializeServicesAsync() {
        await _supabase.TestConnection();

    }

    protected override void LoadContent() {

        _photon = new PhotonManager();

        var settings = _photon.CreateSettings();

        Console.WriteLine(settings.AppIdRealtime);
        Console.WriteLine(settings.AppVersion);


        _photon.ConnectPhotonServer();

        _ = InitializeServicesAsync();

        GumUI.UseKeyboardDefaults();


        GumUI.UseGamepadDefaults();


        textBox = new CustomTextBox(new Rectangle(100, 100, 100, 100));
        textBox.setCallbacks(() => { Console.WriteLine("HEE"); });







        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _font = Content.Load<SpriteFont>("Fonts/MyFont");

        // textbox = new TextBox(new Rectangle((int)screenCenter.X - 150, 100, 300, 50));
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

    }

    protected override void Update(GameTime gameTime) {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape)) {
            Exit();

        }
        GumUI.Update(gameTime);


        textBox.Update(gameTime);

        _photon.Update();

        // textbox.SetCallbacks(() => { Console.WriteLine("HAHAHAHA"); });

        base.Update(gameTime);
    }
    protected override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin();

        GumUI.Draw();


        _spriteBatch.End();

        // TODO: Add your drawing code here

        base.Draw(gameTime);
    }
}
