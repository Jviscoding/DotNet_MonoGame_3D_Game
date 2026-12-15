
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

    private float currentCount = 0;

    private float _posX = 0;
    private float _posZ = 0;



    private float _posY = 0;

    private Vector3 _lightDirection = new Vector3(-1f, -1f, -1f);
    private Vector3 _lightColor = Vector3.One;
    private Vector3 _ambientColor = new Vector3(0.2f, 0.2f, 0.2f);

    Matrix world = Matrix.Identity;

    public Game1() {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        // TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 144);
        InactiveSleepTime = TimeSpan.Zero;
        // IsFixedTimeStep = true;
        // _graphics.IsFullScreen = true;

        _graphics.PreferredBackBufferWidth = 1920;
        _graphics.PreferredBackBufferHeight = 1080;

        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;

        _graphics.PreferredBackBufferWidth = display.Width;
        _graphics.PreferredBackBufferHeight = display.Height;

        // _graphics.IsFullScreen = true;
        _graphics.ApplyChanges();
        // _graphics.SynchronizeWithVerticalRetrace = false;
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

    private void LoadCharacter() {
        string modelPath = Path.Combine(
            AppContext.BaseDirectory,
            "Content",
            "Models",
            "blocky_01_hero.glb"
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



        Console.WriteLine(
    $"Material collection type: {scene.Materials.GetType().FullName}"
);


        foreach (var material in scene.Materials) {
            Console.WriteLine("\n========== MATERIAL ==========");

            Console.WriteLine($"Name: {material.Name}");
            Console.WriteLine($"Type: {material.Type}");

            Console.WriteLine($"Base Color: {material.Color}");
            Console.WriteLine($"Metallic Factor: {material.MetallicFactor}");
            Console.WriteLine($"Roughness Factor: {material.RoughnessFactor}");

            Console.WriteLine($"Normal Scale: {material.NormalScale}");
            Console.WriteLine($"Occlusion Strength: {material.OcclusionStrength}");

            Console.WriteLine($"Emissive Factor: {material.EmissiveFactor}");

            Console.WriteLine($"Has Base Color Texture: {material.Texture?.Texture != null}");
            Console.WriteLine($"Has Normal Map: {material.NormalMap?.Texture != null}");
            Console.WriteLine($"Has Metallic-Roughness Map: {material.MetallicRoughnessMap?.Texture != null}");
            Console.WriteLine($"Has Emissive Map: {material.EmissiveMap?.Texture != null}");
            Console.WriteLine($"Has Occlusion Map: {material.OcclusionMap?.Texture != null}");

            Console.WriteLine($"Alpha Mode: {material.AlphaMode}");
            Console.WriteLine($"Alpha Cutoff: {material.AlphaCutoff}");
            Console.WriteLine($"Is Opaque: {material.IsOpaque}");
            Console.WriteLine($"Is Transparent: {material.IsTransparent}");

            if (material.EmissiveMap?.Texture != null) {
                Console.WriteLine(
                    $"Emissive Texture: " +
                    $"{material.EmissiveMap.Texture.Width} x " +
                    $"{material.EmissiveMap.Texture.Height}"
                );
            }
        }






        Console.WriteLine($"Loaded scene: {scene.GetType().FullName}");

        _sceneInstance = new SceneInstance(scene);

        bool started = _sceneInstance.Play(
            "run",
            true,
            0.2f
        );



        Console.WriteLine($"Idle animation started: {started}");
    }

    protected override void Update(GameTime gameTime) {
        if (
            GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            Keyboard.GetState().IsKeyDown(Keys.Escape)
        ) {
            Exit();
        }

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        UpdateAnimation(deltaTime);
        UpdateMouseRotation();
        UpdateFPS(deltaTime);

        base.Update(gameTime);
    }

    private void UpdateAnimation(float deltaTime) {
        _sceneInstance?.Update(deltaTime);
    }

    private void UpdateMouseRotation() {
        MouseState mouse = Mouse.GetState();

        if (mouse.LeftButton == ButtonState.Pressed) {
            const float sensitivity = 0.01f;

            float deltaX = mouse.X - _previousMouseState.X;
            float deltaY = mouse.Y - _previousMouseState.Y;

            _rotationX += deltaX * sensitivity;
            _rotationY += deltaY * sensitivity;
        }

        _previousMouseState = mouse;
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
            0,
            0,
            0f
        );

        return rotation * modelWorld;
    }

    private Matrix CreateViewMatrix() {
        return Matrix.CreateLookAt(
            world.Translation + CalculateCameraOffset(_rotationX, _rotationY, 10),
            world.Translation,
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


        _renderCommands.Clear();
        _sceneInstance.CollectRenderCommands(_renderCommands);


        if (_renderCommands.Count == 0)
            return;


        // Character world transformation
        // the current transformation of object| posiotion, rotations, scale
        world = CreateCharacterWorldMatrix(
            _renderCommands[0].WorldTransform
        );

        // Camera position and target view
        Matrix view = CreateViewMatrix();

        // How object are rendered on screen
        Matrix projection = CreateProjectionMatrix();




        foreach (RenderCommand command in _renderCommands) {



            DrawRenderCommand(command, view, projection);
        }
    }

    private Vector3 CalculateCameraOffset(float yaw, float pitch, float radius) {
        float horizontal = radius * (float)Math.Cos(pitch);

        float x = horizontal * (float)Math.Sin(yaw);
        float y = radius * (float)Math.Sin(pitch);
        float z = -horizontal * (float)Math.Cos(yaw);

        return new Vector3(x, y, z);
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


        //  World = Scale * Rotation * Translation


        // Shader parameters
        _skinnedEffect.Parameters["World"].SetValue(world);
        _skinnedEffect.Parameters["View"].SetValue(view);
        _skinnedEffect.Parameters["Projection"].SetValue(projection);
        _skinnedEffect.Parameters["Bones"].SetValue(_bonePalette);


        // FUNCTION FOR SETTING TEXTURES AND MATERIALS

        _skinnedEffect.Parameters["MaterialColor"].SetValue(
            command.Material.Color.ToVector4()
        );

        if (command.Material.Texture?.Texture != null) {
            _skinnedEffect.Parameters["BaseColorTexture"].SetValue(
                command.Material.Texture.Texture
            );
        }



        // _skinnedEffect.Parameters["MetallicFactor"].SetValue(
        //     command.Material.MetallicFactor
        //     );

        // _skinnedEffect.Parameters["RoughnessFactor"].SetValue(
        //     command.Material.RoughnessFactor
        // );

        _skinnedEffect.Parameters["EmissiveFactor"].SetValue(
            command.Material.EmissiveFactor.ToVector3()
        );

        if (command.Material.EmissiveMap?.Texture != null) {
            _skinnedEffect.Parameters["EmissiveTexture"].SetValue(
                command.Material.EmissiveMap.Texture
            );
        }

        _skinnedEffect.Parameters["LightDirection"].SetValue(
            Vector3.Normalize(_lightDirection)
        );

        _skinnedEffect.Parameters["LightColor"].SetValue(
            _lightColor
        );

        _skinnedEffect.Parameters["AmbientColor"].SetValue(
            _ambientColor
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
            $"FPS: {_fps}",
            new Vector2(100, 100),
            Color.White,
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
