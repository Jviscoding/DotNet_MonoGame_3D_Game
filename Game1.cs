using System;
using System.Collections.Generic;
using System.IO;

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

using ModelKit;
using HxGLTF.Monogame;
using System.Reflection;
using MyFirstGame.Graphics.Lighting;
using System.Diagnostics;

namespace MyFirstGame;

public class Game1 : Game {
    private readonly GraphicsDeviceManager _graphics;

    private SpriteBatch _spriteBatch;
    private SpriteFont _font;

    // GLB rendering
    private SceneInstance _sceneInstance;
    private Effect _skinnedEffect;

    private readonly List<RenderCommand> _renderCommands = new();
    private readonly Matrix[] _bonePalette = new Matrix[64];

    // Camera rotation
    private float _rotationX;
    private float _rotationY;

    Scene _scene;

    // Mouse input
    private MouseState _previousMouseState;

    // FPS counter
    private float _fpsElapsed;
    private int _fpsFrameCount;
    private int _fps;

    // Smooth FPS-normalized left-to-right movement
    private float _moveTimer = 0f;
    private float _buildingX = 20f;
    private const float BaseCenterX = 20f;
    private const float MoveAmplitude = 15f; // How far left/right it moves (units)
    private const float MoveFrequency = 1.5f;  // Oscillation speed (radians/sec)

    private Vector3 _lightDirection = new Vector3(-1f, -1f, -1f);
    private Vector3 _lightColor = Vector3.One;
    private Vector3 _ambientColor = new Vector3(0.2f, 0.2f, 0.2f);
    private Effect _shadowEffect;

    private DirectionalLightData light;

    Matrix world = Matrix.Identity;
    private RenderTarget2D _shadowMap;

    private Matrix _lightView;
    private Matrix _lightProjection;

    public Game1() {
        _graphics = new GraphicsDeviceManager(this);

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 75);
        InactiveSleepTime = TimeSpan.Zero;
        IsFixedTimeStep = true;

        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        _graphics.PreferredBackBufferWidth = display.Width;
        _graphics.PreferredBackBufferHeight = display.Height;
        _graphics.GraphicsProfile = GraphicsProfile.HiDef;

        _graphics.ApplyChanges();
        _graphics.SynchronizeWithVerticalRetrace = false;
    }

    protected override void Initialize() {
        base.Initialize();
    }

    protected override void LoadContent() {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _shadowMap = new RenderTarget2D(
            GraphicsDevice,
            4096,
            4096,
            false,
            SurfaceFormat.Single,
            DepthFormat.Depth24,
            0,
            RenderTargetUsage.DiscardContents
        );

        _shadowEffect = Content.Load<Effect>("Effects/ShadowDepth");
        _font = Content.Load<SpriteFont>("Fonts/MyFont");
        _skinnedEffect = Content.Load<Effect>("Effects/Skinned");

        foreach (EffectParameter parameter in _skinnedEffect.Parameters) {
            Console.WriteLine($"Shader Parameter: {parameter.Name}");
        }
        LoadCharacter();
    }

    private void UpdateLightMatrices(Vector3 target) {
        Vector3 lightDirection = Vector3.Normalize(light.Direction);
        Vector3 lightPosition = target + lightDirection * 50f;

        Vector3 up = Vector3.Up;
        if (Math.Abs(Vector3.Dot(lightDirection, up)) > 0.99f) {
            up = Vector3.Forward;
        }

        _lightView = Matrix.CreateLookAt(
            lightPosition,
            target,
            up
        );

        _lightProjection = Matrix.CreateOrthographic(
            100f,
            100f,
            1f,
            120f
        );
    }

    private void LoadCharacter() {
        string modelPath = Path.Combine(
            AppContext.BaseDirectory,
            "Content",
            "Models",
            "SAMPLE_MAP_GAME.glb"
        );

        light = GlbLightInspector.LoadDirectionalLight("Content/Models/SAMPLE_MAP_SAMPLE.glb");

        if (!File.Exists(modelPath)) {
            throw new FileNotFoundException(
                "Character model was not found.",
                modelPath
            );
        }

        var parsed = GlbModelLoader.Parse(modelPath);

        _scene = GlbModelLoader.Upload(
            GraphicsDevice,
            parsed
        );

        Console.WriteLine($"Loaded scene: {_scene.GetType().FullName}");
        _sceneInstance = new SceneInstance(_scene);
    }

    protected override void Update(GameTime gameTime) {
        if (
            GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            Keyboard.GetState().IsKeyDown(Keys.Escape)
        ) {
            Exit();
        }

        // Normalized delta time in seconds (independent of FPS)
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        UpdateBuildingMovement(deltaTime);
        UpdateAnimation(deltaTime);
        UpdateMouseRotation();
        UpdateFPS(deltaTime);

        base.Update(gameTime);
    }

    private void UpdateBuildingMovement(float deltaTime) {
        _moveTimer += deltaTime * MoveFrequency;
        _buildingX = BaseCenterX + MathF.Sin(_moveTimer) * MoveAmplitude;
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
        DrawCharacter(_scene);
        DrawDebugInformation();

        base.Draw(gameTime);
    }

    private Matrix CreateViewMatrix() {
        return Matrix.CreateLookAt(
            world.Translation + CalculateCameraOffset(_rotationX, _rotationY, 40),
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

    private void DrawCharacter(Scene scene) {
        if (_sceneInstance == null)
            return;

        _renderCommands.Clear();
        _sceneInstance.CollectRenderCommands(_renderCommands);

        if (_renderCommands.Count == 0)
            return;

        Vector3 buildingPosition = new Vector3(_buildingX, 0f, 0f);

        // Keep camera anchored at BaseCenterX so you can clearly see the building glide left and right
        world = Matrix.CreateTranslation(new Vector3(BaseCenterX, 0f, 0f));

        // Keep shadow frustum centered on the moving building
        UpdateLightMatrices(buildingPosition);

        // 1. Render shadow pass
        RenderShadowMap(buildingPosition);

        // 2. Clear backbuffer and render main scene
        GraphicsDevice.Clear(Color.CornflowerBlue);
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        GraphicsDevice.BlendState = BlendState.Opaque;

        Matrix view = CreateViewMatrix();
        Matrix projection = CreateProjectionMatrix();

        for (int i = 0; i < _renderCommands.Count; i++) {
            RenderCommand command = _renderCommands[i];
            Matrix nodeWorld = _sceneInstance.Scene.Nodes[i].LocalTransform;

            DrawRenderCommand(
                command,
                nodeWorld,
                buildingPosition,
                view,
                projection
            );
        }
    }

    private Vector3 CalculateCameraOffset(float yaw, float pitch, float radius) {
        float horizontal = radius * (float)Math.Cos(pitch);

        float x = horizontal * (float)Math.Sin(yaw);
        float y = radius * (float)Math.Sin(pitch);
        float z = horizontal * (float)Math.Cos(yaw);

        return new Vector3(x, y, z);
    }

    private void DrawRenderCommand(
        RenderCommand command,
        Matrix nodeWorld,
        Vector3 buildingPosition,
        Matrix view,
        Matrix projection
    ) {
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

        _skinnedEffect.Parameters["World"].SetValue(
            nodeWorld * Matrix.CreateTranslation(buildingPosition)
        );
        _skinnedEffect.Parameters["View"].SetValue(view);
        _skinnedEffect.Parameters["Projection"].SetValue(projection);
        _skinnedEffect.Parameters["Bones"].SetValue(_bonePalette);

        _skinnedEffect.Parameters["MaterialColor"].SetValue(
            command.Material.Color.ToVector4()
        );

        if (command.Material.Texture?.Texture != null) {
            _skinnedEffect.Parameters["BaseColorTexture"].SetValue(
                command.Material.Texture.Texture
            );
        }

        if (command.Material.EmissiveMap?.Texture != null) {
            _skinnedEffect.Parameters["EmissiveTexture"].SetValue(
                command.Material.EmissiveMap.Texture
            );
        }

        _skinnedEffect.Parameters["LightDirection"].SetValue(
            Vector3.Normalize(light.Direction)
        );

        _skinnedEffect.Parameters["LightColor"].SetValue(
            light.Color
        );

        _skinnedEffect.Parameters["AmbientColor"].SetValue(
            _ambientColor
        );

        _skinnedEffect.Parameters["LightView"].SetValue(
            _lightView
        );

        _skinnedEffect.Parameters["LightProjection"].SetValue(
            _lightProjection
        );

        _skinnedEffect.Parameters["ShadowMapTexture"].SetValue(
            _shadowMap
        );

        GraphicsDevice.SetVertexBuffer(command.VertexBuffer);
        GraphicsDevice.Indices = command.IndexBuffer;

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
            $"FPS: {_fps} | X: {_buildingX:F2}",
            Vector2.Zero,
            Color.White
        );

        _spriteBatch.End();
    }

    private void RenderShadowMap(Vector3 buildingPosition) {
        GraphicsDevice.SetRenderTarget(_shadowMap);

        GraphicsDevice.Clear(Color.White);

        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        GraphicsDevice.BlendState = BlendState.Opaque;

        for (int i = 0; i < _renderCommands.Count; i++) {
            RenderCommand command = _renderCommands[i];
            Matrix nodeWorld = _sceneInstance.Scene.Nodes[i].LocalTransform;

            Array.Fill(_bonePalette, Matrix.Identity);

            if (command.BoneMatrices != null) {
                Array.Copy(
                    command.BoneMatrices,
                    _bonePalette,
                    command.BoneMatrices.Length
                );
            }

            _shadowEffect.Parameters["World"].SetValue(
                nodeWorld * Matrix.CreateTranslation(buildingPosition)
            );

            _shadowEffect.Parameters["LightView"].SetValue(_lightView);
            _shadowEffect.Parameters["LightProjection"].SetValue(_lightProjection);
            _shadowEffect.Parameters["Bones"].SetValue(_bonePalette);

            GraphicsDevice.SetVertexBuffer(command.VertexBuffer);
            GraphicsDevice.Indices = command.IndexBuffer;

            foreach (EffectPass pass in _shadowEffect.CurrentTechnique.Passes) {
                pass.Apply();

                GraphicsDevice.DrawIndexedPrimitives(
                    command.PrimitiveType,
                    0,
                    0,
                    command.PrimitiveCount
                );
            }
        }

        GraphicsDevice.SetRenderTarget(null);
    }

    protected override void UnloadContent() {
        _sceneInstance?.Dispose();
        _skinnedEffect?.Dispose();

        base.UnloadContent();
    }
}
