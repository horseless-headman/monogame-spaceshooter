using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
//add enemies standing still when shooting.
//Set "maxLevelProgression" low to skip to the boss.

namespace ettEgetSpel
{
    public class Game1 : Game
    {   static private List<Vector2> __epiceasteregg = new List<Vector2>(); static private int __epicwesteregg = 0;
        private GraphicsDeviceManager _graphics;
        private SpriteBatch spriteBatch;        
        SpriteFont text;
        private FrameCounter _frameCounter = new FrameCounter();
        public Rectangle gameArea;
        public enum gameState
        {
            title,
            play,
            gameOver,
            victoryAchieved
            //Paused, bossfight, gameReport
        }
        public gameState gst;
        public KeyboardState keyboardState = new KeyboardState();
        public Random Ran;
        public GameTime gameTime;

        // LEVEL PROGRESSION

        public float totalLevelProgression = 0; //When it reaches mLP the boss spawns.
        public float maxLevelProgression = 5000;   
        public float LPgainedFromTime; // in the future it'll be 60 * gametime.seconds. We need to account for time not spent playing (start menu).
        public float LPperEnemy = 600; // 600 per enemy(+ n for clearing waves)
        public float LPgainedFromEnemies;
        public float LPperCoin = 360;  // 360 per coin 
        public float LPgainedFromCoins;
        public float LPonHit = 6000;
        public float LPgainedFromHits;
        // The sources of LP are tracked for points, and because LP from time is re-synced to seconds every frame.
        // tLP = 60 * seconds + other sources of LP.

        public bool Bossfight = false;
        public WaveController waveController = new WaveController();
        public class WaveController
        {
            public List<Enemy> Wave = new List<Enemy>();
            public  bool activeWave = false;
            int timeSinceWave = 0;
            int waveCount = 0;
            //ideally we'd have some sort of struct/array for different types to be scaleable but oh well.
            
            public void SpawnWave(Game1 game)
            {
                Wave.Clear();
                waveCount++;
                
                int enemiesToSpawn;
                switch (waveCount)
                {
                    case (<=2):
                        enemiesToSpawn = waveCount * (4 - waveCount) + game.Ran.Next(0, 1); // 3, 4 to 4,5
                        break;
                    case (<=4):
                        enemiesToSpawn = (waveCount - 1) * 3; //6, 9 
                        break;
                    case (<=5):
                        enemiesToSpawn = waveCount + game.Ran.Next(-1,1); // 4 to 6
                        break;
                    case (<= 9): 
                        enemiesToSpawn = waveCount; //6, 7, 8, 9
                        break;
                    default: //10 and over
                        enemiesToSpawn = Math.Clamp(waveCount + game.Ran.Next(-5, 2), 0,  waveCount < 20 ? waveCount : 20); // 5, 6, 7... to 12, 13, 14..., maxing out at 20.
                        break;
                }

                for (int i = 0; i < enemiesToSpawn; i++)
                {
                    int typeToSpawn = game.Ran.Next(0, 100);
                    //Ran is bad apparently
                    Enemy badman = new Enemy(new Vector2(game.Ran.Next(0, game.gameArea.Width), 0), new Vector2(0, 2), game.bugShip, 4, 30, "bug");
                    if (typeToSpawn > 50)
                        badman = new Enemy(new Vector2(game.Ran.Next(0, game.gameArea.Width), 0), new Vector2(game.Ran.Next(-1, 1), 3), game.slimeShip, 3, 25, "slime");
                    /*switch(typeToSpawn)
                    {                        
                        default:
                            badman = new Enemy(new Vector2(game.Ran.Next(0, game.gameArea.Width), 0), new Vector2(game.Ran.Next(-1, 1), 3), game.slimeShip, 3, 25, "slime");
                            break;
                        case (0):
                            badman = new Enemy(new Vector2(game.Ran.Next(0, game.gameArea.Width), 0), new Vector2(0, 2), game.bugShip, 4, 30, "bug");
                            break;
                    }*/
                    Wave.Add(badman);
                }

                foreach (Enemy badman in Wave)
                    game.Enemies.Add(badman);
            }

            public void Tick(Game1 game)
            {                
                timeSinceWave++;
                activeWave = game.Enemies.Any();

                if (!activeWave && timeSinceWave > 240)
                    SpawnWave(game);
            }
        }

        //Pickups: Regular coin gives 1 HP and is randomly spawned.
        // Red coins decrease fire delay by 3, and blue coins increase damage by 1.
        // They are spawned upon clearing a wave "perfectly".

        // future:
        // LP when hit forces you to face the boss sooner, so with less HP (time to recover) and fewer powerups.
        

        // OBJECTS
        //These guys care about BEING hit, but don't check if they touch other things.
        //Note that large bosses must not be touchable, otherwise you can sit inside (unless they can home? ecks dee)
        public PlayerShip Player;
        public Boss bigBoss;
        public List<Ship> Enemies = new List<Ship>();

        //These guys care about hitting OTHER things, but don't care if they are touched.
        public List<Projectile> FriendlyProjectiles = new List<Projectile>();
        public List<Projectile> EnemyProjectiles = new List<Projectile>();
        //Separate projectile lists mean we don't need to check faction.
        public List<Pickup> Pickups = new List<Pickup>();
        //things that don't care about touching anything but the player. They move and detect collision, that's all.

        //public List<PhysicalObject> Everything = new List<PhysicalObject>();//basic behaviour; draw, move, update timers and such. Remains unused for now.

        // TEXTURES
        Texture2D TitleScreen;
        Texture2D EndScreen;
        Texture2D VictoryScreen;
        Texture2D button;
        public static Texture2D error;

        //Projectile Textures
        public Texture2D circle;
        public Texture2D coin;
        public Texture2D pinkBullet;
        public Texture2D greenBullet;
        public Texture2D longBullet;
        public Texture2D steelSabot;

        // Enemy textures
        public Texture2D bugShip;
        public Texture2D slimeShip;
        public Texture2D starBoss;
        /*public void LoadStaticTextures()
        {      
            //unused. kept because I want to know if this might be good in general.
            //EnemyBug.ClassTexture = bugShip;
        }*/
        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            _graphics.PreferredBackBufferWidth = 800;
            _graphics.PreferredBackBufferHeight = 600;
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        //*****************************************************************************
        //*****************************************************************************

        protected override void Initialize()
        {
            Ran = new Random();
            gameArea = new Rectangle(0, 0, 800, 600);
            Player = new PlayerShip(M.ScreenPercentage(gameArea,50, 80), 10, 10);            
            base.Initialize();
        }

        protected override void LoadContent()
        {
            spriteBatch = new SpriteBatch(GraphicsDevice);

            text = Content.Load<SpriteFont>("Text");
            error = Content.Load<Texture2D>("Sprites/ErrorFallback");
            button = Content.Load<Texture2D>("Sprites/ui/buttonBlank");
            TitleScreen = Content.Load<Texture2D>("Sprites/ui/TitleScreen");
            EndScreen = Content.Load<Texture2D>("Sprites/ui/EndScreen");
            VictoryScreen = Content.Load<Texture2D>("Sprites/victoryScreen");

            //TEXTURES for stuff that doesn't need to exist yet
            pinkBullet = Content.Load<Texture2D>("Sprites/PinkRedProjectile");
            greenBullet = Content.Load<Texture2D>("Sprites/GreenProjectile");
            longBullet = Content.Load<Texture2D>("Sprites/longBullet");
            steelSabot = Content.Load<Texture2D>("Sprites/steelSabot");

            bugShip = Content.Load<Texture2D>("Sprites/Bug");
            slimeShip = Content.Load<Texture2D>("Sprites/slimeShip");
            starBoss = Content.Load<Texture2D>("Sprites/LargeStar");
            coin = Content.Load<Texture2D>("Sprites/Coin");

            //ASSIGN to things that exist at gamestart
            Player.Texture = Content.Load<Texture2D>("Sprites/ship/sws0");

            /*ASSIGN to classes that don't exist yet. Junk, as no objects exist at the start.
            //LoadStaticTextures();
            foreach (var o in Everything)
            {
                if (o.Texture == null)
                    o.Texture = error;
                o.MakeHitbox();
            }*/
        }

        protected override void Update(GameTime gameTime)
        {            
            keyboardState = Keyboard.GetState();
            Ran = new Random();

            //MENUS that skip Update() in here.
            switch (gst)
            {   //Since the most things by far happen while playing I don't want it indented for formatting reasons, so we use GOTO instead of a while.                     
                case (gameState.title):
                    StartMenu.RunStartMenu(this);
                    goto MOVEON;
                case (gameState.gameOver):                    
                    goto MOVEON;
                case (gameState.victoryAchieved):
                    goto MOVEON;
            }


            
            if (!Bossfight)
                waveController.Tick(this);

            //1. Basic updates - move, update hitboxes. Await respawn, make projectiles.
            //2. First control - Are we hit? Are we onscreen (if not, vanish)? Examine where we have ended up.
            //3. Secondary updates - If we're alive and well, execute more complex behaviour.

            // 1.
            // Ships move and shoot. Projectiles and pickups move. 
            Player.Behaviour(this);
            foreach (var o in Enemies.ToList())
            {
                o.Behaviour(this);
            }
            foreach (var o in FriendlyProjectiles.ToList())
            {
                o.Behaviour(this);
            }
            foreach (var o in EnemyProjectiles.ToList())
            {
                o.Behaviour(this);
            }
            foreach (var o in Pickups.ToList())
            {
                o.Behaviour(this);
            }

            // 2.
            // First projectiles hit enemies and the player. The surviving enemies then check if they're outside.
            // Lastly the player checks if they touched any pickups.
            foreach (var o in FriendlyProjectiles.ToList())
                o.ChecksFriendlyVersion(this);           
            foreach (var o in EnemyProjectiles.ToList())
                o.ChecksEnemyVersion(this);
            foreach (var o in Enemies.ToList())
                o.Checks(this);
            foreach (var o in Pickups.ToList())
                o.Checks(this);
            Player.Checks(this);

            LPgainedFromTime++;
            totalLevelProgression = LPgainedFromCoins + LPgainedFromEnemies + LPgainedFromHits +LPgainedFromTime; 
            //This won't be accurate because LP from time is calculated every frame, not every second, but it works closely enough to be ignorable.
            
            if (totalLevelProgression >= maxLevelProgression)
            {
                if (!Enemies.Contains(bigBoss))
                {
                    bigBoss = new Boss(M.ScreenPercentage(gameArea, 50, 0), new Vector2(2, 0), starBoss, 50, 40);
                    Enemies.Add(bigBoss);
                }
                Bossfight = true;
            }
        MOVEON:
            Toggle.RecordKeyStatesForNextTick(this);
            base.Update(gameTime);
        }

        //*****************************************************************************
        //*****************************************************************************

        protected override void Draw(GameTime gameTime)
        {
            if (gst == gameState.title)
                GraphicsDevice.Clear(Color.Black);
            else if (gst == gameState.gameOver)
                GraphicsDevice.Clear(Color.Red);
            else
                GraphicsDevice.Clear(Color.MidnightBlue);                        
            spriteBatch.Begin();           

            switch (gst)
            {
                case (gameState.title):
                    spriteBatch.Draw(TitleScreen, Vector2.Zero, Color.White);

                    spriteBatch.Draw(button, M.ScreenPercentage(gameArea, 20, 70), Color.White);
                    if (StartMenu.button == StartMenu.StartMenuButtons.Play)
                        spriteBatch.DrawString(text, "BEGIN", M.ScreenPercentage(gameArea, 25, 71), Color.Green);
                    else
                        spriteBatch.DrawString(text, "BEGIN", M.ScreenPercentage(gameArea, 25, 71), Color.White);

                    spriteBatch.Draw(button, M.ScreenPercentage(gameArea, 40, 70), Color.White);
                    if (StartMenu.button == StartMenu.StartMenuButtons.Filler)
                        spriteBatch.DrawString(text, "Godmode", M.ScreenPercentage(gameArea, 43, 71), Color.Yellow);
                    else
                        spriteBatch.DrawString(text, "Godmode", M.ScreenPercentage(gameArea, 43, 71), Color.White);

                    spriteBatch.Draw(button, M.ScreenPercentage(gameArea, 60, 70), Color.White);
                    if (StartMenu.button == StartMenu.StartMenuButtons.Exit)
                        spriteBatch.DrawString(text, "EXIT", M.ScreenPercentage(gameArea, 65, 71), Color.Red);
                    else
                        spriteBatch.DrawString(text, "EXIT", M.ScreenPercentage(gameArea, 65, 71), Color.White);

                    foreach(var v in __epiceasteregg)
                        spriteBatch.Draw(Content.Load<Texture2D>("Sprites/ErrorFallback"), v, Color.White);

                    spriteBatch.DrawString(text, "Godmode: " + Player.godmode.ToString(), new Vector2(350, 100), Color.White);

                    goto DRAWN;
                case (gameState.gameOver):
                    spriteBatch.Draw(EndScreen, Vector2.Zero, Color.White);
                    goto DRAWN;
                case (gameState.victoryAchieved):
                    spriteBatch.Draw(VictoryScreen, Vector2.Zero, Color.White);
                    goto DRAWN;
            }           
            
            foreach (PhysicalObject o in Pickups)
            {
                spriteBatch.Draw(o.Texture, o.Position, Color.White);                
            }
            foreach (Enemy o in Enemies)
            {
                spriteBatch.Draw(o.Texture, o.Position, Color.White);
                //DrawRectangle(o.Hitbox, Color.Fuchsia);                
            }
            //for (int i = 0; i < Enemies.Count; i++)
              //  spriteBatch.DrawString(text, Enemies[i].HP.ToString(), new Vector2(300, 10 * i), Color.Orange);
            spriteBatch.Draw(Player.Texture, Player.Position, Color.White);
            foreach (PhysicalObject o in FriendlyProjectiles)
            {
                spriteBatch.Draw(o.Texture, o.Position, Color.White);
                //DrawRectangle(o.Hitbox, Color.Green);
            }
            foreach (PhysicalObject o in EnemyProjectiles)
            {
                spriteBatch.Draw(o.Texture, o.Position, Color.White);
                //DrawRectangle(o.Hitbox, Color.Red);
            }

            spriteBatch.DrawString(text, "X: " + Player.Speed.X.ToString(), Vector2.Zero, Color.White);
            spriteBatch.DrawString(text, "Y: " + Player.Speed.Y.ToString(), new Vector2(0, 20), Color.White);
            spriteBatch.DrawString(text, "HP: " + Player.HP.ToString(), new Vector2(0, 40), Color.Green);
            spriteBatch.DrawString(text, "Damage: " + Player.dam.ToString(), new Vector2(0, 60), Color.White);
            spriteBatch.DrawString(text, "Fire delay: " + Player.rateOfFire.ToString(), new Vector2(0, 80), Color.White);
            spriteBatch.DrawString(text, "Godmode: " + Player.godmode.ToString(), new Vector2(0, 100), Color.White);


            if (Bossfight)
                spriteBatch.DrawString(text, "BOSS HP: " + bigBoss.HP.ToString(), M.ScreenPercentage(gameArea, 50, 0), Color.Red);
            else
                spriteBatch.DrawString(text, totalLevelProgression.ToString(), M.ScreenPercentage(gameArea, 50, 0), Color.Yellow);

            var deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _frameCounter.Update(deltaTime);
            var fps = string.Format("FPS: {0}", _frameCounter.AverageFramesPerSecond);
            spriteBatch.DrawString(text, fps, M.ScreenPercentage(gameArea, 90, 0), Color.OliveDrab);


        DRAWN:
            spriteBatch.End();
            base.Draw(gameTime);
        }        

        public static class StartMenu
        {
            public enum StartMenuButtons //Left -> Right
            {
                Play,
                Filler,
                Exit
            }
            public static StartMenuButtons button;

            public static void RunStartMenu(Game1 game)
            {
                if (Toggle.Toggled(game, Keys.Right)) //Doesn't work because something is wrong with toggle. 
                {
                    if (button == StartMenuButtons.Exit) //loop to the leftmost (START)
                        button = 0;
                    else
                        button++;
                }
                if (Toggle.Toggled(game, Keys.Left))
                {
                    if (button == 0) //loop back around to the rightmost (EXIT)
                        button = StartMenuButtons.Exit;
                    else
                        button--; // Left
                }

                if (Toggle.Toggled(game, Keys.Enter))
                {
                    switch (button)
                    {
                        case StartMenuButtons.Play:
                            game.gst = gameState.play;
                            break;

                        case StartMenuButtons.Filler:
                            game.Player.godmode = !game.Player.godmode;
                            __epicwesteregg++;
                            if (__epicwesteregg > 7)
                                __epiceasteregg.Add(new Vector2(game.Ran.Next(0, game.Window.ClientBounds.Width), game.Ran.Next(0, game.Window.ClientBounds.Height)));
                            break;

                        case StartMenuButtons.Exit:
                            game.Exit();
                            break;
                    }                        
                }
            }
        }


        //stackoverflow.com/a/11432298
        //For hitbox debugging.
        private static Texture2D rect;
        private void DrawRectangle(Rectangle coords, Color color)
        {
            if (rect == null)
            {
                rect = new Texture2D(GraphicsDevice, 1, 1);
                rect.SetData(new[] { Color.White });
            }
            spriteBatch.Draw(rect, coords, color);
        }
        //---------------------------------------------------------------------------------------------------------------
    } //-----------------------------------------------------------------------------------------------------------------
      //-------------------------------------------------------------------------------------------------------------------

    public static class Toggle //will be updated every frame and notice differences.
    {
        public static KeyboardState previousState;
        public static bool firstTime = true;
        public static bool Toggled(Game1 game, Keys targetKey)
        {
            if (firstTime) 
            {
                previousState = game.keyboardState;
                firstTime = false; 
                return false; 
                //Whatever key we're checking wasn't checked before, so it must have been toggled. Or?
                //Nope. If we don't have anything to check we pass false.
            }//if we don't have a previous keyboardState to compare to we just pass.

            return previousState.IsKeyUp(targetKey) && game.keyboardState.IsKeyDown(targetKey);            
            //Ideally it'd just return (IsKeyUp && IsKeyDown) and THEN update previousState.
        }

        public static void RecordKeyStatesForNextTick(Game1 game)
        { //Doing this in Toggled means that previousState would get overwritten, making it unusable for any following calls.
            previousState = game.keyboardState;
        }
    }   

    public static class M
    {
        public static Vector2 ScreenPercentage(Rectangle R, float xPercent, float yPercent)
        {
            return new Vector2((xPercent / 100) * R.Width, yPercent / 100 * R.Height);
        }

        public static Vector2 AlignTexturesX(Texture2D created, Texture2D origin, Vector2 p)
        {
            return new Vector2(p.X + (origin.Width - created.Width) / 2, p.Y); 
        }
    }

    //Taken from stackoverflow.com/a/20679895
    public class FrameCounter
    {
        public long TotalFrames { get; private set; }
        public float TotalSeconds { get; private set; }
        public float AverageFramesPerSecond { get; private set; }
        public float CurrentFramesPerSecond { get; private set; }

        public const int MaximumSamples = 100;

        private Queue<float> _sampleBuffer = new();

        public void Update(float deltaTime)
        {
            CurrentFramesPerSecond = 1.0f / deltaTime;

            _sampleBuffer.Enqueue(CurrentFramesPerSecond);

            if (_sampleBuffer.Count > MaximumSamples)
            {
                _sampleBuffer.Dequeue();
                AverageFramesPerSecond = _sampleBuffer.Average(i => i);
            }
            else
            {
                AverageFramesPerSecond = CurrentFramesPerSecond;
            }

            TotalFrames++;
            TotalSeconds += deltaTime;
        }
    }



}

//Old Update method:
/*
           //-----------------------------PLAYER MOVEMENT-----------------------------
           // SIMPLE EDITION: NO MOVEMENT UNLESS PROMPTED. We should implement acceleration once the conversion to PhysObj and hitbox nonsense is done.

           player.HandleMovement(this);

           /* ACCELERATION EDITION
            * 
           // MOVEMENT
           // (Cap the speed you can reach to keep the game playable)
           // For boundaries: 1. Prevent acceleration by running into a border.
           // 2. Bouncing: Add some vector in the opposite direction that's a percentage of the collision speed, and
           // Then "lose" some velocity (bring speed closer to 0 by some constant). Our goal is for bouncing to eventually stop you. Or? 


           if (keyboardState.IsKeyDown(Keys.Right) || keyboardState.IsKeyDown(Keys.D))
               circleSpeed.X += circleAcc.X;
           if (keyboardState.IsKeyDown(Keys.Left) || keyboardState.IsKeyDown(Keys.A))
               circleSpeed.X -= circleAcc.X;

           if (keyboardState.IsKeyDown(Keys.Up) || keyboardState.IsKeyDown(Keys.W))
               circleSpeed.Y -= circleAcc.Y;
           if (keyboardState.IsKeyDown(Keys.Down) || keyboardState.IsKeyDown(Keys.S))
               circleSpeed.Y += circleAcc.Y;

           circleSpeed.Y += 0.2f; //Gravity

           //  COLLISION WITH THE WORLD BORDER
           // -32 is a buffer for the sprite's size.
           if (circlePos.X >= Window.ClientBounds.Width - 32 || circlePos.X < 0)
               circleSpeed.X *= -1;
           //if(circlePos.X < 0)
               //circlePos.X += circleSpeed.X;

           if (circlePos.Y >= Window.ClientBounds.Height - 32 || circlePos.Y < 0)
               circleSpeed.Y *= -1;
           //if (circlePos.Y < 0)
               //circlePos.Y += circleSpeed.Y;

           circlePos += circleSpeed;          

           //-------------------------------SHOOTING------------------------------- //This is how I want everything to look eventually.
           player.UpdateShotTimer();
           player.HandleShooting(this); //Key detection is done inside the method.
           player.MoveAndDeleteBullets(this);
           //-----------------------------BUG MOVEMENT-----------------------------

           if (Timer.Time % 600 == 0) //PS: 10 seconds is enough time for bugs to pass the screen ~twice.
           {
               foreach (var deadbug in deadBugs.ToList())
               {
                   deadbug.Respawn(this);
                   bugs.Add(deadbug);
                   deadBugs.Remove(deadbug);
               }
           }

           foreach (var deadbug in deadBugs)
               deadbug.MoveAndDeleteBullets(this);

           foreach (var bug in bugs.ToList())
           {
               bug.UpdateShotTimer();
               bug.Shoot(this);
               bug.MoveAndDeleteBullets(this);
               bug.Position.Y += bug.Speed.Y;
               if (bug.Position.Y > Window.ClientBounds.Height + bug.Texture.Height)
               {
                   bug.Position.Y = Ran.Next(-90, -30);
                   bug.Position.X = Ran.Next(bug.Texture.Width, Window.ClientBounds.Width - bug.Texture.Width); //To do: Make sure they don't overlap.
               }   // Right now the bugs will all respawn at the same time, so we can just check for a "respawn frame" where we can reroll their hitboxes without interfering with the game.
           }

           //-------------------------HITBOXES & COLLISIONS------------------------

           UpdateHitbox(player);            

           foreach (var coin in coins.ToList())
           {
               UpdateHitbox(coin);

               if (player.Hitbox.Intersects(coin.Hitbox))         //(CheckCollision(player.Hitbox, coin.Hitbox))
                   coins.Remove(coin);
           }

           foreach (var bug in bugs.ToList())
           {
               UpdateHitbox(bug);

               //Check if the player is hit
               foreach (var bul in bug.Bullets.ToArray()) //Hitboxes are already updated
               {
                   if (!player.GodMode)
                       if (CheckCollision(bul.Hitbox, player.Hitbox))
                       {
                           player.Hit = true;
                       }
               }

               //Check if we're hit
               foreach (var bullet in player.Bullets.ToArray()) // Arrays are supposedly a bit faster and we're checking a lot of bullets.
               {
                   if (CheckCollision(bug.Hitbox, bullet.Hitbox))
                   {
                       bugs.Remove(bug);
                       player.Bullets.Remove(bullet);
                       deadBugs.Add(bug);
                   }
               }
           }
           */