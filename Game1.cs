
using System;
using System.Collections.Generic;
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

    private BasicEffect _effect;
    private VertexPositionColor[] _cubeVertices;

    private float _rotation = 0f;

    private float _previousMousePosX = 0;
    private float _previousMousePosY = 0;

    private float _rotationY = 0;
    private float _rotationX = 0;
    public Game1() {

        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 144.0);

        // _supabase = new();
    }

    private void CreateCube() {
        var vertices = new List<VertexPositionColor>();

        float s = 1f;

        // Front face
        AddFace(vertices,
            new Vector3(-s, -s, s),
            new Vector3(-s, s, s),
            new Vector3(s, s, s),
            new Vector3(s, -s, s),
            Color.Red);

        // Back face
        AddFace(vertices,
            new Vector3(s, -s, -s),
            new Vector3(s, s, -s),
            new Vector3(-s, s, -s),
            new Vector3(-s, -s, -s),
            Color.Blue);

        // Left face
        AddFace(vertices,
            new Vector3(-s, -s, -s),
            new Vector3(-s, s, -s),
            new Vector3(-s, s, s),
            new Vector3(-s, -s, s),
            Color.Green);

        // Right face
        AddFace(vertices,
            new Vector3(s, -s, s),
            new Vector3(s, s, s),
            new Vector3(s, s, -s),
            new Vector3(s, -s, -s),
            Color.Yellow);

        // Top face
        AddFace(vertices,
            new Vector3(-s, s, s),
            new Vector3(-s, s, -s),
            new Vector3(s, s, -s),
            new Vector3(s, s, s),
            Color.Orange);

        // Bottom face
        AddFace(vertices,
            new Vector3(-s, -s, -s),
            new Vector3(-s, -s, s),
            new Vector3(s, -s, s),
            new Vector3(s, -s, -s),
            Color.Purple);

        _cubeVertices = vertices.ToArray();
    }

    private void AddFace(List<VertexPositionColor> vertices, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) {

        // First triangle
        vertices.Add(new VertexPositionColor(a, color));
        vertices.Add(new VertexPositionColor(b, color));
        vertices.Add(new VertexPositionColor(c, color));

        // Second triangle
        vertices.Add(new VertexPositionColor(a, color));
        vertices.Add(new VertexPositionColor(c, color));
        vertices.Add(new VertexPositionColor(d, color));
    }

    protected override void Initialize() {
        // TODO: Add your initialization logic here
        // GumUI.Initialize(this, Gum.Forms.DefaultVisualsVersion.V3);

        base.Initialize();

    }

    private async Task InitializeServicesAsync() {
        await _supabase.TestConnection();

    }

    protected override void LoadContent() {

        // _photon = new PhotonManager();

        // var settings = _photon.CreateSettings();

        // Console.WriteLine(settings.AppIdRealtime);
        // Console.WriteLine(settings.AppVersion);


        // // _photon.ConnectPhotonServer();

        // _ = InitializeServicesAsync();

        // GumUI.UseKeyboardDefaults();


        // GumUI.UseGamepadDefaults();


        // textBox = new CustomTextBox(new Rectangle(100, 100, 100, 100));
        // textBox.setCallbacks(() => { Console.WriteLine("HEE"); });







        // _spriteBatch = new SpriteBatch(GraphicsDevice);

        // _font = Content.Load<SpriteFont>("Fonts/MyFont");

        // textbox = new TextBox(new Rectangle((int)screenCenter.X - 150, 100, 300, 50));
        // _pixel = new Texture2D(GraphicsDevice, 1, 1);
        // _pixel.SetData(new[] { Color.White });

        _effect = new BasicEffect(GraphicsDevice) {
            VertexColorEnabled = true
        };

        CreateCube();

    }

    protected override void Update(GameTime gameTime) {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape)) {
            Exit();

        }
        // GumUI.Update(gameTime);


        // textBox.Update(gameTime);

        // _photon.Update();

        // textbox.SetCallbacks(() => { Console.WriteLine("HAHAHAHA"); });

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;


        base.Update(gameTime);

        base.Update(gameTime);
    }
    protected override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        // _spriteBatch.Begin();

        // GumUI.Draw();

        MouseState mouse = Mouse.GetState();

        int mouseX = mouse.X;
        int mouseY = mouse.Y;
        float sensitivity = 0.01f;

        float deltaX = mouse.X - _previousMousePosX;
        float deltaY = mouse.Y - _previousMousePosY;

        if (mouse.LeftButton == ButtonState.Pressed) {
            _rotationY += deltaX * sensitivity;
            _rotationX += deltaY * sensitivity;
        }


        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;

        // World Matrix
        _effect.World = Matrix.CreateRotationX(_rotationX) * Matrix.CreateRotationY(_rotationY);
        // Camera
        _effect.View = Matrix.CreateLookAt(
            new Vector3(0, 0, 5),
            Vector3.Zero,
            Vector3.Up
        );

        // Projection
        _effect.Projection = Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(45f),
            GraphicsDevice.Viewport.AspectRatio,
            0.1f,
            100f
        );

        // Render
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes) {
            pass.Apply();

            GraphicsDevice.DrawUserPrimitives(
                PrimitiveType.TriangleList,
                _cubeVertices,
                0,
                _cubeVertices.Length / 3
            );
        }


        _previousMousePosX = mouseX;
        _previousMousePosY = mouseY;

        // _spriteBatch.End();

        // // TODO: Add your drawing code here

        base.Draw(gameTime);
    }
}
