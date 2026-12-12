// --------------------------------------------------------------------------------------------------------------------
// <copyright company="Photon Engine">Photon Engine 2024</copyright>
// <summary>Shows how to use the Photon features with minimal "game" code.</summary>
// <author>developer@photonengine.com</author>
// --------------------------------------------------------------------------------------------------------------------




#if UNITY_2019_1_OR_NEWER
#define SUPPORTED_UNITY
#endif


namespace DemoParticle
{
    using Photon.Client;
    using Photon.Realtime;
    using System.Collections;


    /// <summary>Represents a Player in a Room to store the related values: Position and Color.</summary>
    /// <remarks>
    /// Instances are handled internally by the GameLogic (via AddParticlePlayer and RemoveParticlePlayer).
    /// The GameLogic.LocalPlayer represents this user's player (in the room).
    ///
    /// This class does not make use of networking directly. It gets updated by incoming events but
    /// the actual sending and receiving is handled in GameLogic.
    ///
    /// The WriteEv* and ReadEv* methods are simple ways to create event-content per player.
    ///
    /// The LocalPlayer per client will actually send data. This is used to update the remote clients.
    /// The other instances are used to read and keep the state.
    /// Receiving clients identify the corresponding Player and call ReadEv* to update the (remote) player.
    ///
    /// Read the remarks in WriteEvMove.
    /// </remarks>
    public class ParticlePlayer
    {
        private static readonly (int dx, int dy)[] Directions =
        {
            ( 0, -1), // N
            ( 1, -1), // NE
            ( 1,  0), // E
            ( 1,  1), // SE
            ( 0,  1), // S
            (-1,  1), // SW
            (-1,  0), // W
            (-1, -1), // NW
        };

        public GameLogic GameLogic;
        private Player player;
        private int direction;

        public int PosX { get; set; }
        public int PosY { get; set; }
        public int Color { get; set; }

        private int LastUpdateTimestamp { get; set; }
        public int UpdateAge { get { return GameLogic.Timestamp - this.LastUpdateTimestamp; } }


        public bool IsLocal
        {
            get { return this.player.IsLocal; }
        }

        public int ActorNumber
        {
            get { return this.player.ActorNumber; }
        }

        public string NickName
        {
            get { return this.player.NickName; }
        }


        /// <summary>
        /// Stores this client's "group interest currently set on server" of this player (not necessarily the current one).
        /// </summary>
        public byte VisibleGroup { get; set; }


        public ParticlePlayer(GameLogic gameLogic, Player p)
        {
            this.GameLogic = gameLogic;
            this.player = p;
        }

        /// <summary>Creates a random color by generating a new integer and setting the highest byte to 255.</summary>
        /// <remarks>RGB colors can be represented as integer (3 bytes, ignoring the first which represents alpha).</remarks>
        internal void RandomizeColor()
        {
            this.Color = (int)((uint)SupportClass.ThreadSafeRandom.Next() | 0xFF000000);
        }

        /// <summary>Randomizes position within the gridSize.</summary>
        internal void RandomizePosition()
        {
            if (this.GameLogic == null)
            {
                return;
            }

            this.PosX = SupportClass.ThreadSafeRandom.Next() % this.GameLogic.GridSize;
            this.PosY = SupportClass.ThreadSafeRandom.Next() % this.GameLogic.GridSize;
            this.direction = SupportClass.ThreadSafeRandom.Next() % Directions.Length;
        }

        /// <summary>
        /// Moves the player in one of 8 directions. On reaching the grid border the heading
        /// deflects (the offending axis flips), then a low-probability random rotation is
        /// applied: ~15% chance of a one-step turn, ~5% chance of a two-step turn.
        /// </summary>
        internal void MoveRandom()
        {
            if (this.GameLogic == null)
            {
                return;
            }

            int max = this.GameLogic.GridSize - 1;
            (int dx, int dy) = Directions[this.direction];

            // Deflect at the border before considering a random turn.
            if (this.PosX + dx < 0 || this.PosX + dx > max) dx = -dx;
            if (this.PosY + dy < 0 || this.PosY + dy > max) dy = -dy;
            this.direction = IndexOfDirection(dx, dy);

            // Random rotation: 5% two-step, 15% one-step, 80% unchanged.
            int roll = SupportClass.ThreadSafeRandom.Next() % 100;
            int delta = 0;
            if (roll < 5)
            {
                delta = (SupportClass.ThreadSafeRandom.Next() % 2 == 0) ? -2 : 2;
            }
            else if (roll < 20)
            {
                delta = (SupportClass.ThreadSafeRandom.Next() % 2 == 0) ? -1 : 1;
            }
            this.direction = (this.direction + delta + Directions.Length) % Directions.Length;

            (int mdx, int mdy) = Directions[this.direction];
            this.PosX += mdx;
            this.PosY += mdy;

            this.ClampPosition();
        }

        private static int IndexOfDirection(int dx, int dy)
        {
            for (int i = 0; i < Directions.Length; i++)
            {
                if (Directions[i].dx == dx && Directions[i].dy == dy)
                {
                    return i;
                }
            }
            return 0;
        }


        /// <summary>Checks if a position is in the grid (still on the board) and corrects it if needed.</summary>
        public void ClampPosition()
        {
            if (this.GameLogic == null)
            {
                return;
            }

            int max = this.GameLogic.GridSize - 1;
            this.PosX = System.Math.Clamp(this.PosX, 0, max);
            this.PosY = System.Math.Clamp(this.PosY, 0, max);
        }

        /// <summary>
        /// Converts the player info into a string.
        /// </summary>
        /// <returns>String showing basic info about this player.</returns>
        public override string ToString()
        {
            return $"{this.NickName} ({this.ActorNumber})";
        }

        PhotonHashtable evContent = new PhotonHashtable();
        private bool sendByteArray = true;

        /// <summary>Creates a position update PhotonHashtable to be used as content for a "move" event.</summary>
        /// <remarks>
        /// As with event codes, the content of this event is defined for the purpose of this demo.
        /// Your game (e.g.) could use floats as positions or you send a height and actions or state info.
        ///
        /// In this demo, we use Hashtables as event content. The way it is used here creates some garbage every time
        /// data is sent. To avoid this, a more advanced approach would be to send a byte[] directly.
        /// Look into using ByteArraySlice if you want to achieve "zero allocation" event sending and receiving.
        ///
        /// When using Hashtables, it makes sense to use integer or byte keys, which use few bytes in serialized form.
        /// Of course this is not a requirement.
        ///
        /// The position can only go up to 128 in this demo, so a byte[] a good and lean choice here.
        /// </remarks>
        /// <returns>PhotonHashtable for event "move" to update others</returns>
        public object WriteEvMove()
        {
            if (this.sendByteArray)
            {
                if (this.posBinary == null)
                {
                    posBinary = new byte[] { (byte)this.PosX, (byte)this.PosY };
                }

                this.posBinary[0] = (byte)this.PosX;
                this.posBinary[1] = (byte)this.PosY;
                return this.posBinary;
            }

            evContent[(byte)1] = new byte[] { (byte)this.PosX, (byte)this.PosY };
            return this.evContent;
        }

        private byte[] posBinary;

        /// <summary>Reads the PhotonHashtable received as "move" event.</summary>
        public void ReadEvMove(PhotonHashtable evContent)
        {
            if (evContent.ContainsKey((byte)1))
            {
                byte[] posArray = (byte[])evContent[(byte)1];
                this.PosX = posArray[0];
                this.PosY = posArray[1];
            }
            else if (evContent.ContainsKey("1"))
            {
                // js client event support (those can't send with byte-keys)
                var posArray = (object[])evContent["1"];   // NOTE: this is subject to change while we update the serialization in JS/Server
                this.PosX = System.Convert.ToByte(posArray[0]);
                this.PosY = System.Convert.ToByte(posArray[1]);
            }
            this.LastUpdateTimestamp = GameLogic.Timestamp;
        }

        /// <summary>Reads the PhotonHashtable received as "move" event.</summary>
        public void ReadEvMove(ByteArraySlice evContent)
        {
            this.PosX = evContent.Buffer[0];
            this.PosY = evContent.Buffer[1];
            bool a = evContent.Release();
            this.LastUpdateTimestamp = GameLogic.Timestamp;
        }

        /// <summary>Creates the "custom content" PhotonHashtable sent as color update.</summary>
        /// <returns>PhotonHashtable for event "color" to update others. See WriteEvMove for more remarks on event content.</returns>
        public PhotonHashtable WriteEvColor()
        {
            PhotonHashtable evContent = new PhotonHashtable();
            evContent[(byte)1] = this.Color;
            return evContent;
        }

        /// <summary>Reads the "custom content" PhotonHashtable received as color update.</summary>
        public void ReadEvColor(PhotonHashtable evContent)
        {
            if (evContent.ContainsKey((byte)1))
            {
                this.Color = (int)evContent[(byte)1];
            }
            else if (evContent.ContainsKey("1"))
            {
                // js client event support (those can't send with byte-keys)
                this.Color = System.Convert.ToInt32(evContent["1"]);
            }
            this.LastUpdateTimestamp = GameLogic.Timestamp;
        }
    }
}
