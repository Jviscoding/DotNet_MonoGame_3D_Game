using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MyFirstGame.UI;



public abstract class UIComponents{
    public Rectangle Bounds {get; set;}
    public bool Visible {get; set;} = true;


    protected UIComponents(Rectangle bounds)
    {
        Bounds = bounds;
    }

    public abstract void Update(GameTime gameTime);
    public abstract void Draw(SpriteBatch spriteBatch, SpriteFont spriteFont, Texture2D pixel);
}