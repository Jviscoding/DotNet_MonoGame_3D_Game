
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using Gum.Forms.Controls;
using Gum.Forms.DefaultVisuals.V3;
using Gum.DataTypes.Variables;
using Gum.Wireframe;

namespace MyFirstGame.UI.Components;

public class CustomTextBox : UIComponents {
    private readonly TextBox _gumTextBox;
    private KeyboardState _previousKeyboard;

    public string Text => _gumTextBox.Text;

    public bool IsFocused => _gumTextBox.IsFocused;

    public int MaxLength { get; set; } = 31;

    public event Action EnterPressed;
    public event Action FocusGained;
    public event Action FocusLost;

    private bool _previousFocus;

    private Action callbacks;

    public CustomTextBox(Rectangle bounds)
        : base(bounds) {
        Bounds = bounds;
        _gumTextBox = new TextBox();

        _gumTextBox.X = bounds.X;
        _gumTextBox.Y = bounds.Y;
        _gumTextBox.Width = bounds.Width;
        _gumTextBox.Height = bounds.Height;
        _gumTextBox.Anchor(Anchor.Center);

        _gumTextBox.Placeholder = "Enter Room Name";

        if (_gumTextBox.Visual is TextBoxVisual visual) {
            // 1. Background (NineSliceRuntime)
            visual.BackgroundColor = Color.Transparent;

            // 2. Typed Text & Placeholder (TextRuntime)
            visual.TextInstance.Color = Color.White;
            visual.PlaceholderTextInstance.Color = new Color(130, 140, 160);

            // 3. Caret & Selection Highlight (ColoredRectangleRuntime)
            visual.CaretColor = Color.Orange;
            visual.SelectionInstance.Color = new Color(70, 130, 220, 120);
            visual.FocusedIndicatorColor = Color.Transparent;

            // 4. Custom Fonts (if using a custom .fnt file in Content)
            // visual.TextInstance.UseCustomFont = true;
            // visual.TextInstance.CustomFontFile = "Fonts/MyFont.fnt";
            // visual.PlaceholderTextInstance.UseCustomFont = true;
            // visual.PlaceholderTextInstance.CustomFontFile = "Fonts/MyFont.fnt";

            // 5. Override Hover / Focus States (otherwise Gum resets colors on mouse hover/focus)
            var category = visual.Categories["TextBoxCategory"];

            var enabledState = category.States.Find(s => s.Name == "Enabled");
            enabledState.Variables.Add(new VariableSave { Name = "Background.Color", Value = new Color(25, 28, 36) });

            var highlightedState = category.States.Find(s => s.Name == "Highlighted"); // Hover
            highlightedState.Variables.Add(new VariableSave { Name = "Background.Color", Value = new Color(38, 44, 58) });

            var focusedState = category.States.Find(s => s.Name == "Focused"); // Typing
            focusedState.Variables.Add(new VariableSave { Name = "Background.Color", Value = new Color(45, 52, 70) });
        }
        _gumTextBox.AddToRoot();
    }

    public override void Draw(
        SpriteBatch spriteBatch,
        SpriteFont spriteFont,
        Texture2D pixel) {
        // Gum handles its own TextBox rendering.
    }

    public override void Update(GameTime gameTime) {
        // Limit text length.
        if (_gumTextBox.Text.Length > MaxLength) {
            _gumTextBox.Text = _gumTextBox.Text[..MaxLength];
            _gumTextBox.CaretIndex = MaxLength;
        }

        // Detect focus changes.
        bool focused = _gumTextBox.IsFocused;

        if (focused != _previousFocus) {
            _previousFocus = focused;

            if (focused)
                FocusGained?.Invoke();
            else
                FocusLost?.Invoke();
        }

        // Detect Enter press.
        KeyboardState currentKeyboard = Keyboard.GetState();

        bool enterPressed =
            currentKeyboard.IsKeyDown(Keys.Enter) &&
            _previousKeyboard.IsKeyUp(Keys.Enter);

        if (focused && enterPressed) {
            callbacks?.Invoke();
        }
        _previousKeyboard = currentKeyboard;
    }


    public void setCallbacks(Action action) {
        callbacks = action;
    }
}
