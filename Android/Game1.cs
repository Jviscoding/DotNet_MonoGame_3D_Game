
using System;
using System.Collections.Generic;
using System.IO;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

using ModelKit;
using HxGLTF.Monogame;

namespace MyFirstGame.AndroidApp;


public class Game1 : Game {
    private readonly GraphicsDeviceManager _graphics;

    private SpriteBatch _spriteBatch;
    private SpriteFont _font;

    // GLB rendering
    private SceneInstance _sceneInstance;
    private Effect _skinnedEffect;

    private readonly List<RenderCommand> _renderCommands = new();
    private readonly Matrix[] _bonePalette = new Matrix[64];

    // Character rotation
    private float _rotationX;
    private float _rotationY;

    // Mouse input
    private MouseState _previousMouseState;

    // FPS counter
    private float _fpsElapsed;
    private int _fpsFrameCount;
    private int _fps;

    public Game1() {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        IsFixedTimeStep = false;
        _graphics.SynchronizeWithVerticalRetrace = false;
    }

    protected override void Initialize() {
        base.Initialize();
    }

    protected override void LoadContent() {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _font = Content.Load<SpriteFont>("Fonts/MyFont");
        _skinnedEffect = Content.Load<Effect>("Effects/Skinned");

        LoadCharacter();
    }

    private string GetModelPath(string assetPath) {
#if ANDROID
        var context = global::Android.App.Application.Context;

        string modelPath = Path.Combine(
            context.FilesDir!.AbsolutePath,
            assetPath
        );

        string? directory = Path.GetDirectoryName(modelPath);

        if (!string.IsNullOrEmpty(directory)) {
            Directory.CreateDirectory(directory);
        }

        if (!File.Exists(modelPath)) {
            using Stream assetStream = context.Assets.Open(assetPath);
            using FileStream outputStream = File.Create(modelPath);

            assetStream.CopyTo(outputStream);
        }

        return modelPath;
#else
        return Path.Combine(
            AppContext.BaseDirectory,
            assetPath
        );
#endif
    }

    private void LoadCharacter() {
        string modelPath = GetModelPath(
            "Content/Models/blocky_01_hero.glb"
        );

        if (!File.Exists(modelPath)) {
            throw new FileNotFoundException(
                "Character model was not found.",
                modelPath
            );
        }

        var parsed = GlbModelLoader.Parse(modelPath);

        Scene scene = GlbModelLoader.Upload(
            GraphicsDevice,
            parsed
        );

        Console.WriteLine($"Loaded scene: {scene.GetType().FullName}");

        _sceneInstance = new SceneInstance(scene);

        bool started = _sceneInstance.Play(
            "dance",
            true,
            0.2f
        );

        foreach (var property in scene.GetType().GetProperties()) {
            Console.WriteLine(
                $"SCENE PROPERTY: {property.PropertyType.Name} {property.Name}"
            );


        }

        foreach (var pros in _sceneInstance.GetType().GetProperties()) {
            Console.WriteLine(
                $"INSTANCE PROPERTY: {pros.PropertyType.Name} {pros.Name}"
            );
        }

        Console.WriteLine($"Idle animation started: {started}");
    }

    private void UpdateMouseRotation() {
        MouseState mouse = Mouse.GetState();

        if (mouse.LeftButton == ButtonState.Pressed) {
            const float sensitivity = 0.01f;

            float deltaX = mouse.X - _previousMouseState.X;
            float deltaY = mouse.Y - _previousMouseState.Y;

            _rotationY += deltaX * sensitivity;
            _rotationX += deltaY * sensitivity;
        }

        _previousMouseState = mouse;
    }
    protected override void Update(GameTime gameTime) {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Update character animation
        _sceneInstance?.Update(deltaTime);

        // Update mouse rotation
        UpdateMouseRotation();

        // Update FPS counter
        UpdateFPS(deltaTime);

        base.Update(gameTime);
    }

    private void UpdateFPS(float deltaTime) {
        _fpsElapsed += deltaTime;
        _fpsFrameCount++;

        if (_fpsElapsed >= 1f) {
            _fps = (int)Math.Round(
                _fpsFrameCount / _fpsElapsed
            );

            _fpsElapsed = 0f;
            _fpsFrameCount = 0;
        }
    }

    protected override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        DrawCharacter();
        DrawDebugInformation();

        base.Draw(gameTime);
    }

    private Matrix CreateCharacterWorldMatrix(Matrix modelWorld) {
        Matrix rotation = Matrix.CreateFromYawPitchRoll(
            _rotationY,
            _rotationX,
            0f
        );

        return rotation * modelWorld;
    }

    private Matrix CreateViewMatrix() {
        return Matrix.CreateLookAt(
            new Vector3(0, 1, 5),
            new Vector3(0, 1, 0),
            Vector3.Up
        );
    }

    private Matrix CreateProjectionMatrix() {
        return Matrix.CreatePerspectiveFieldOfView(
            MathHelper.ToRadians(45f),
            GraphicsDevice.Viewport.AspectRatio,
            0.1f,
            100f
        );
    }

    private void DrawCharacter() {
        if (_sceneInstance == null)
            return;

        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        GraphicsDevice.BlendState = BlendState.Opaque;

        Matrix view = CreateViewMatrix();
        Matrix projection = CreateProjectionMatrix();

        _renderCommands.Clear();

        _sceneInstance.CollectRenderCommands(_renderCommands);

        foreach (RenderCommand command in _renderCommands) {
            DrawRenderCommand(command, view, projection);
        }
    }

    private void DrawRenderCommand(
        RenderCommand command,
        Matrix view,
        Matrix projection
    ) {
        // Initialize bone palette
        Array.Fill(_bonePalette, Matrix.Identity);

        if (command.BoneMatrices != null) {
            if (command.BoneMatrices.Length > _bonePalette.Length) {
                throw new InvalidOperationException(
                    "Character has more bones than the shader supports."
                );
            }

            Array.Copy(
                command.BoneMatrices,
                _bonePalette,
                command.BoneMatrices.Length
            );
        }

        // Character world transformation
        Matrix world = CreateCharacterWorldMatrix(
            command.WorldTransform
        );

        // Shader parameters
        _skinnedEffect.Parameters["World"].SetValue(world);
        _skinnedEffect.Parameters["View"].SetValue(view);
        _skinnedEffect.Parameters["Projection"].SetValue(projection);
        _skinnedEffect.Parameters["Bones"].SetValue(_bonePalette);

        _skinnedEffect.Parameters["MaterialColor"].SetValue(
            command.Material.Color.ToVector4()
        );

        // Bind buffers
        GraphicsDevice.SetVertexBuffer(command.VertexBuffer);
        GraphicsDevice.Indices = command.IndexBuffer;

        // Draw mesh
        foreach (EffectPass pass in _skinnedEffect.CurrentTechnique.Passes) {
            pass.Apply();

            GraphicsDevice.DrawIndexedPrimitives(
                command.PrimitiveType,
                0,
                0,
                command.PrimitiveCount
            );
        }
    }

    private void DrawDebugInformation() {
        _spriteBatch.Begin();

        _spriteBatch.DrawString(
            _font,
            $"FPSSTTTTawdaAAAAAAAAAAAAawdwa: {_fps}",
             new Vector2(50, 50),
            Color.Yellow,
            0f,
            Vector2.Zero,
            2,
            SpriteEffects.None,
            0f
        );

        _spriteBatch.End();
    }

    protected override void UnloadContent() {
        _sceneInstance?.Dispose();
        _skinnedEffect?.Dispose();

        base.UnloadContent();
    }
}
