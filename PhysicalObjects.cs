using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.NetworkInformation;


//ATTENTION
//5 jun 
//We need to figure out a good way to handle hits.
//foreach object check collision
//if so pass own parameters to object's GetHit method.
//one list for every class of objects.
//all this above needs a better method of deleting an object. or does it?
//when bug hit game.bugs.remove(this)
//should work.
namespace ettEgetSpel
{
    //!!! The texture from Game1 is passed to the lowest classes, only then are we specific enough that we know which one to use.
    //Virtual - exists on it's own and gets changed. What we want.
    //Abstract - empty and needs an override. 
    abstract public class PhysicalObject //I should make this an abstract.
    {
        public Texture2D Texture;
        public Vector2 Position;
        public Vector2 Speed;
        public Rectangle Hitbox;
        public void MakeHitbox()
        {
            Hitbox = new Rectangle(Convert.ToInt32(Position.X), Convert.ToInt32(Position.Y), Texture.Width, Texture.Height);
        }
        public void UpdateHitbox() 
        {   //Sync hitbox to our position. The updating based on texture is of questionable use but *shrug*
            Hitbox.X = Convert.ToInt32(Position.X);
            Hitbox.Y = Convert.ToInt32(Position.Y);
            if (Texture != null)
            try
            {                
                Hitbox.Width = Texture.Width;
                Hitbox.Height = Texture.Height;
            }
            catch
            {
                Texture = Game1.error; 
                Hitbox.Width = Texture.Width;
                Hitbox.Height = Texture.Height;
            }
        }

        
        public bool OutsideBorder(Game1 game)
        {
            return (Position.X < 0 - Texture.Width|| Position.X > game.gameArea.Width + Texture.Width || Position.Y < 0 - Texture.Height || Position.Y > game.gameArea.Height + Texture.Height);
        }

        // Basic methods - virtual them? 
        public virtual void Behaviour(Game1 game)
        {
            Move();
            UpdateHitbox();
        }
        public virtual void Move()
        {
            Position += Speed;
        }
        
    }
    
    abstract public class Ship : PhysicalObject
    {
        public int HP { get; set; }
        public int rateOfFire; //screw encapsulation!
        protected int framesSinceShot = 0;
        public virtual void HandleBeingHit(Projectile p)
        {
            HP -= p.damage;
            p.BeAffectedByThingHit(true);
        }
        public abstract void Checks(Game1 game);

    }

    public class PlayerShip : Ship
    {
        public bool godmode;
        float maxSpeed = 4f;
        float accelerationStep = 0.3f;
        public int dam = 1;
        public PlayerShip(Vector2 pos, int rof, int hp)
        {
            Position = pos;
            rateOfFire = rof;
            HP = hp;
        }

        public override void Behaviour(Game1 game)
        {
            Move(game.keyboardState, game);
            UpdateHitbox();

            HandleShooting(game);
        }        

        public void Move(KeyboardState keyboardState, Game1 game) 
        {
            /* //ACCELERATION-based movement
            if (keyboardState.IsKeyDown(Keys.Right) || keyboardState.IsKeyDown(Keys.D))
                Speed.X += accelerationStep;
            if (keyboardState.IsKeyDown(Keys.Left) || keyboardState.IsKeyDown(Keys.A))
                Speed.X -= accelerationStep;

            if (keyboardState.IsKeyDown(Keys.Up) || keyboardState.IsKeyDown(Keys.W))
                Speed.Y -= accelerationStep;
            if (keyboardState.IsKeyDown(Keys.Down) || keyboardState.IsKeyDown(Keys.S))
                Speed.Y += accelerationStep;
            */
            /* //acceleration upgraded
            if ((keyboardState.IsKeyDown(Keys.Right) || keyboardState.IsKeyDown(Keys.D)) && Speed.X < maxSpeed)
                Speed.X += accelerationStep;
            if ((keyboardState.IsKeyDown(Keys.Left) || keyboardState.IsKeyDown(Keys.A)) && Speed.X > -maxSpeed)
                Speed.X -= accelerationStep;

            if ((keyboardState.IsKeyDown(Keys.Up) || keyboardState.IsKeyDown(Keys.W)) && Speed.Y > -maxSpeed)
                Speed.Y -= accelerationStep;
            if ((keyboardState.IsKeyDown(Keys.Down) || keyboardState.IsKeyDown(Keys.S)) && Speed.Y < maxSpeed)
                Speed.Y += accelerationStep;

            //Throttle - bring to 0.
            if (keyboardState.IsKeyDown(Keys.E))
            {
                //avoids very small non-zero values.
                if (Math.Abs(Speed.X) < accelerationStep)
                    Speed.X = 0;
                else
                {
                    if (Speed.X < 0)
                        Speed.X += accelerationStep * 0.5f;
                    if (Speed.X > 0)
                        Speed.X -= accelerationStep * 0.5f;
                }                
            }
            if (keyboardState.IsKeyDown(Keys.Q))
            {
                if (Math.Abs(Speed.Y) < accelerationStep)
                    Speed.Y = 0;
                else
                {
                    if (Speed.Y < 0)
                        Speed.Y += accelerationStep * 0.5f;
                    if (Speed.Y > 0)
                        Speed.Y -= accelerationStep * 0.5f;
                }
            }

            Position += Speed;


            if (Position.X >= game.Window.ClientBounds.Width - Texture.Width)
            { 
                Position.X = game.Window.ClientBounds.Width - Texture.Width;
                Speed.X = 0;
            }
            if (Position.X < 0)
            {
                Position.X = 0;
                Speed.X = 0;
            }

            if (Position.Y >= game.Window.ClientBounds.Height - Texture.Height)
                Position.Y = game.Window.ClientBounds.Height - Texture.Height;
            if (Position.Y < 0)
            {
                Position.Y = 0;
                Speed.Y = 0;
            }
            */

            bool noXkey = true;
            bool noYkey = true;
            if ((keyboardState.IsKeyDown(Keys.Right) || keyboardState.IsKeyDown(Keys.D)))
            {
                Speed.X += accelerationStep;
                noXkey = false;
            }
            if ((keyboardState.IsKeyDown(Keys.Left) || keyboardState.IsKeyDown(Keys.A)))
            {
                Speed.X -= accelerationStep;
                noXkey = false;
            }

            if ((keyboardState.IsKeyDown(Keys.Up) || keyboardState.IsKeyDown(Keys.W)))
            {
                Speed.Y -= accelerationStep;
                noYkey = false;
            }
            if ((keyboardState.IsKeyDown(Keys.Down) || keyboardState.IsKeyDown(Keys.S)))
            {
                Speed.Y += accelerationStep;
                noYkey = false;
            }

            //Slight inertia, or instant stop?
            bool inertia = true; //here for quick editing.
            float inertiafactor = 0.4f; //lower = longer time to stop.

            if (inertia)
            {                
                if (noXkey)
                {
                    //avoids very small leftover values by forcing them down to 0.
                    if (Math.Abs(Speed.X) < accelerationStep)
                        Speed.X = 0;
                    else
                    {
                        if (Speed.X < 0)
                            Speed.X += accelerationStep * inertiafactor;
                        if (Speed.X > 0)
                            Speed.X -= accelerationStep * inertiafactor;
                    }
                }
                if (noYkey)
                {
                    if (Math.Abs(Speed.Y) < accelerationStep)
                        Speed.Y = 0;
                    else
                    {
                        if (Speed.Y < 0)
                            Speed.Y += accelerationStep * inertiafactor;
                        if (Speed.Y > 0)
                            Speed.Y -= accelerationStep * inertiafactor;
                    }
                }
            }
            else
            {
                if (noXkey) Speed.X = 0;
                if (noYkey) Speed.Y = 0;
            }

            Speed.X = Math.Clamp(Speed.X, -maxSpeed, maxSpeed);
            Speed.Y = Math.Clamp(Speed.Y, -maxSpeed, maxSpeed);
            
            Position += Speed;


            if (Position.X >= game.Window.ClientBounds.Width - Texture.Width)
            {
                Position.X = game.Window.ClientBounds.Width - Texture.Width;
                Speed.X = 0;
            }
            if (Position.X < 0)
            {
                Position.X = 0;
                Speed.X = 0;
            }

            if (Position.Y >= game.gameArea.Height - Texture.Height)
            {
                Position.Y = game.gameArea.Height - Texture.Height;
                Speed.Y = 0;
            }
            if (Position.Y < 0)
            {
                Position.Y = 0;
                Speed.Y = 0;
            }
        }        
        public void HandleShooting(Game1 game)
        {            
            if (framesSinceShot > rateOfFire && (game.keyboardState.IsKeyDown(Keys.Enter) || game.keyboardState.IsKeyDown(Keys.Z)))
            {
                Shoot(game);
                framesSinceShot = 0;
            }
            framesSinceShot++;
        }
        public void Shoot(Game1 game)
        {
            game.FriendlyProjectiles.Add(new Projectile(game, M.AlignTexturesX(game.pinkBullet, Texture, Position), -5, Speed, 4, 0.03f, 1, 0.01f, game.pinkBullet, dam));
        }

        public void increaseROF(int increase)
        {
            if (rateOfFire - increase > 3)
                rateOfFire -= increase;
            else
                rateOfFire = 3;
        }

        

        public override void Checks(Game1 game)
        {
            //done AFTER our HP was modified by HandleBeingHit
            if (HP <= 0 && !godmode)
            {
                game.gst = Game1.gameState.gameOver;
            }
            //foreach (var o in game.Pickups.ToList())
        }
    }

    //***********************************************************************************************//
    //***********************************************************************************************//

    public class Enemy : Ship
    {   
        bool Shooting = false;
        int shootingActionCooldown;
        public string enemyType { get; set; }
        public Enemy(Vector2 pos, Vector2 speed, Texture2D texture, int hp, int rof, string type)
        {            
            Position = pos;
            Speed = speed;
            Texture = texture;
            MakeHitbox();
            HP = hp;
            rateOfFire = rof;
            enemyType = type;
        }

        public override void Behaviour(Game1 game)
        {
            Move();
            UpdateHitbox();

            HandleShooting(game);
            /*//Find projectiles. Just have a Projectiles list fucks sake.
            List<Projectile> FUCK = new List<Projectile>();
            foreach (PhysicalObject p in game.Everything.ToList())
            {
                if (p.GetType().IsSubclassOf(typeof(Projectile)))
                {
                    FUCK.Add((Projectile)p);
                }
            }

            //Now that we found projectiles, collision check and die if hit. 
            foreach (Projectile p in FUCK.ToList())
            {
                if (p.Hitbox.Intersects(Hitbox))
                {
                    HP--;
                    game.Everything.Remove(p);
                }
            }
            if (HP <= 0)
                game.Everything.Remove(this);

            
            if (framesSinceShot % 12 == 0 && game.Player.Position.Y > Position.Y && Math.Abs(game.Player.Position.X - Position.X) < 800)
                Shoot(game);
            framesSinceShot++;*/
        }
        public void HandleShooting(Game1 game)
        {
            if (framesSinceShot > rateOfFire || framesSinceShot == 0 && Position.Y > game.gameArea.Y / 5)
            {
                Shoot(game);
                framesSinceShot = 0;
            }
            framesSinceShot++;
        }
        public virtual void Shoot(Game1 game)
        {
            if (enemyType == "slime")
                game.EnemyProjectiles.Add(new Projectile(game, M.AlignTexturesX(game.greenBullet, Texture, Position), 1f, Speed, 2, 0.03f, 1, 0.04f, game.greenBullet));
            if (enemyType == "bug")
                game.EnemyProjectiles.Add(new Projectile(game, M.AlignTexturesX(game.greenBullet, Texture, Position), 1.5f, Speed * 0.75f, 6, 0.08f, 2, 0.2f, game.greenBullet));            
        }
        public override void Checks(Game1 game)
        {
            if (HP <= 0)
            {
                game.Enemies.Remove(this);
                game.LPgainedFromEnemies += game.LPperEnemy;
                switch (game.Ran.Next(0, 8))
                {
                    case (8):
                        game.Pickups.Add(new Pickup(this.Position, new Vector2(0, Speed.Y), game.coin, 2));
                        break;
                    case (7):
                        game.Pickups.Add(new Pickup(this.Position, new Vector2(0, Speed.Y), game.coin, 1));
                        break;
                    case (6):
                    case (5):
                    case (4):
                        game.Pickups.Add(new Pickup(this.Position, new Vector2(0, Speed.Y), game.coin, 0));
                        break;
                    default:
                        break;
                }
            }
            else if (OutsideBorder(game))
            {
                game.Enemies.Remove(this);
            }
        }
    }

    public class Boss : Enemy
    {
        public Boss(Vector2 pos, Vector2 speed, Texture2D texture, int hp, int rof) : base(pos, speed,  texture,  hp,  rof,  "boss")
        {
            MakeHitbox();
        }

        public override void Checks(Game1 game)
        {
            if (HP <= 0)
            {
                game.gst = Game1.gameState.victoryAchieved;
            }

            if (Position.X >= game.gameArea.Width - Texture.Width)
            {
                Position.X = game.gameArea.Width - Texture.Width;
                Speed.X = -2;
            }
            if (Position.X < 0)
            {
                Position.X = 0;
                Speed.X = 2;
            }
        }

        public override void Shoot(Game1 game)
        {
            game.EnemyProjectiles.Add(new Projectile(game, M.AlignTexturesX(game.longBullet, Texture, Position) + new Vector2(0, Texture.Height), 2f, Speed, 1, 0.02f, 0, 0.0f, game.longBullet));
        }
    }
    

    public class Pickup : PhysicalObject
    {
        public int pickupType;

        public Pickup(Vector2 pos, Vector2 speed, Texture2D txt,int type)
        {
            Position = pos;
            Speed = speed;
            Texture = txt;
            pickupType = type;
            MakeHitbox();
        }

        public void Checks(Game1 game)
        {
            if (OutsideBorder(game))
                game.Pickups.Remove(this);

            if (Hitbox.Intersects(game.Player.Hitbox))
            {
                switch (pickupType)
                {
                    case 0:
                        game.Player.HP++;                        
                        break;
                    case 1:
                        game.Player.increaseROF(3);
                        break;
                    case 2:
                        game.Player.dam++;
                        break;
                }
                game.LPgainedFromCoins += game.LPperCoin;
                game.Pickups.Remove(this);
            }
        }
    }
}



/*
    public class Pickup : PhysicalObject
    {
        bool Hit;
        public Pickup(float xPos, float yPos, float xSpd, float ySpd) : base(xPos, yPos, xSpd, ySpd)
        {
            Hit = false;
        }
    }

    public class Player : PhysicalObject
    {
        public bool GodMode = false; //For debugging, for now.
        Random Ran = new Random();
        public Texture2D ProjectileTexture;
        public List<PhysicalObject> Bullets = new List<PhysicalObject>();

        public static int fireRate;
        public int shotTimer = fireRate;
        public int bulletSpreadFactor;
        public int bulletSpeed;

        public bool Hit = false;
        public Player(float xPos, float yPos, float xSpd, float ySpd, Game1 game, int firerate, int bullspread, int bullspd) : base(xPos, yPos, xSpd, ySpd)
        {
            Texture = game.Content.Load<Texture2D>("Sprites/Circle"); //Ok, problem: The object is made in Init, content is Loaded after.
            game.MakeHitbox(this);
            ProjectileTexture = game.Content.Load<Texture2D>("Sprites/PinkRedProjectile");
            fireRate = firerate;
            bulletSpreadFactor = bullspread;
            bulletSpeed = bullspd;
        }
        public void UpdateShotTimer() //This is silly. Will we call a method for everything that needs a timer updated?
        {
            if (shotTimer == 0)
            {
                shotTimer = fireRate; //Wait, isn't the timer being reset before HandleShooting() checks it? Why does this work?
            }
            else
            {
                shotTimer--;
            }
            //Tried having this be a bool returner.
        }

        public void HandleShooting(Game1 game)
        {
            //Now that I think about it having the condition baked into the method might be unwise, what if we want to force the player to shoot or something like that?
            if ((game.keyboardState.IsKeyDown(Keys.Z) || game.keyboardState.IsKeyDown(Keys.Enter)) && shotTimer == 0)
            {
                PhysicalObject bullet = new PhysicalObject(Position.X + Texture.Width / 2 - (ProjectileTexture.Width / 2), Position.Y - 7, Ran.Next(-bulletSpreadFactor, bulletSpreadFactor) * 0.1f, bulletSpeed);
                bullet.Texture = ProjectileTexture;
                game.MakeHitbox(bullet);
                Bullets.Add(bullet);
            }
        }

        public void MoveAndDeleteBullets(Game1 game)
        {
            foreach (var bullet in Bullets.ToList())
            {
                bullet.Position.Y -= bullet.Speed.Y; //1. Move
                bullet.Position.X += bullet.Speed.X;

                if (bullet.Position.Y > game.Window.ClientBounds.Height) //2. Delete offscreen ones
                    Bullets.Remove(bullet); //Issue: Bullets are not deleted? Test this again.
            }

            foreach (var bullet in Bullets) // 3. Update hitboxes for the remainging ones.
                game.UpdateHitbox(bullet);
        }

        public void HandleMovement(Game1 g)
        {
            if (g.keyboardState.IsKeyDown(Keys.Right) || g.keyboardState.IsKeyDown(Keys.D))
                Position.X += Speed.X;
            if (g.keyboardState.IsKeyDown(Keys.Left) || g.keyboardState.IsKeyDown(Keys.A))
                Position.X -= Speed.X;

            if (g.keyboardState.IsKeyDown(Keys.Up) || g.keyboardState.IsKeyDown(Keys.W))
                Position.Y -= Speed.Y;
            if (g.keyboardState.IsKeyDown(Keys.Down) || g.keyboardState.IsKeyDown(Keys.S))
                Position.Y += Speed.Y;

            //  BOUNDARY COLLISION

            if (Position.X >= g.Window.ClientBounds.Width - Texture.Width)
                Position.X = g.Window.ClientBounds.Width - Texture.Width;
            if (Position.X < 0)
                Position.X = 0;

            if (Position.Y >= g.Window.ClientBounds.Height - Texture.Height)
                Position.Y = g.Window.ClientBounds.Height - Texture.Height;
            if (Position.Y < 0)
                Position.Y = 0;
        }
    }

    public class Enemy : PhysicalObject
    {
        bool Hit; //Hit and awaiting respawn?
        Texture2D ProjectileTexture;
        public List<PhysicalObject> Bullets = new List<PhysicalObject>();
        Random Ran = new Random();

        public static int fireRate;
        public int shotTimer = fireRate;
        public int bulletSpeed;
        public Enemy(float xPos, float yPos, float xSpd, float ySpd, Game1 game, int firerate, int bulletspeed) : base(xPos, yPos, xSpd, ySpd)
        {
            Hit = false;
            ProjectileTexture = game.Content.Load<Texture2D>("Sprites/PinkRedProjectile");//game.bullet_img; //Add a mirrored or enemy version
            fireRate = firerate; //"this" can't be used with statics? Makes sense tbh.
            bulletSpeed = bulletspeed; //Negative since our projectiles travel down.
        }

        public void UpdateShotTimer()
        {
            if (shotTimer == 0)
                shotTimer = fireRate;
            else
                shotTimer--;
        }

        public void Shoot(Game1 game)
        {
            if (shotTimer == 0)
            {
                PhysicalObject bullet = new PhysicalObject(Position.X + Texture.Width / 2 - (ProjectileTexture.Width / 2), Position.Y - 7, Ran.Next(-2, 2) * 0.1f, bulletSpeed);
                bullet.Texture = ProjectileTexture;
                game.MakeHitbox(bullet);
                Bullets.Add(bullet);
            }
        }
        public void MoveAndDeleteBullets(Game1 game)
        {
            foreach (var bullet in Bullets.ToList())
            {
                bullet.Position.Y -= bullet.Speed.Y; //1. Move
                bullet.Position.X += bullet.Speed.X;

                if (bullet.Position.Y < 0 || bullet.Position.X < 0 || bullet.Position.X > game.Window.ClientBounds.Width)
                    Bullets.Remove(bullet); //Maybe bullets can all be in a universal list
            }

            foreach (var bullet in Bullets)
                game.UpdateHitbox(bullet);
        }

        public void AwaitRespawn() { }

        public void Respawn(Game1 game)
        {
            //shotTimer = 0; //Not needed for now.
            Position.Y = Ran.Next(-90, -30);
            Position.X = Ran.Next(Texture.Width, game.Window.ClientBounds.Width - Texture.Width); //To do: Make sure they don't overlap.
        }
    }
    */
//Issue: Bullets from dead bugs are deleted- we need a list for "orphaned" projectiles.
//Bugs could be respawned & re-used to lower the amount of created objects. Would also solve the orphan projectile issue discussed above.
//Might also be worth it to look into a global timer for fire delays.


//Give Player and Enemies a common parent since they share a lot? PS: Flip enemy texture up, they'll be rotated.
//But how far do we want to go with inheritance? Move might as well be made universal to all PhysObjects.
// I think that there are roughly three "branches" of inheritance:
/* Ship -> Player, Enemies (all kinds, including bosses as a subclass, since they have unique behaviour). 
   Things that move and shoot. Enemies all have hostility and being hit by us in common.*/
// Projectile -> different kinds of bullets. They move and have their quirks and effects by themselves.
// Environment -> Terrain, Pickups. They have collision detection and cause effects (damage / powerups & points). These should stay still.