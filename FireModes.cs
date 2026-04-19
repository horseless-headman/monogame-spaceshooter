using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.NetworkInformation;

namespace ettEgetSpel
{
    public class Projectile : PhysicalObject
    {
        public int damage = 1;
        bool deleteMe=false;
        public Projectile(Game1 game, Vector2 pos, float baseSpeed, Vector2 shooterSpeed,int xD, float xV, int yD, float yV, Texture2D texture)
        {
            Position = pos;
            Texture = texture;
            MakeHitbox();
            //xDeviation and xVariance - one is a whole number, the other narrows those whole numbers to a smaller range.
            float xDeviation = game.Ran.Next(-xD, xD) * xV + shooterSpeed.X * 0.25f; //arbitrary values for now.
            float yDeviation = game.Ran.Next(-yD, yD) * yV + shooterSpeed.Y * 0.5f; //This should represent the projectile's mass, how much of the shooter's energy is transferred, but... 
            Speed = new Vector2(xDeviation, baseSpeed + yDeviation);

        }

        public Projectile(Game1 game, Vector2 pos, float baseSpeed, Vector2 shooterSpeed, int xD, float xV, int yD, float yV, Texture2D texture, int dmg)
        {
            Position = pos;
            Texture = texture;
            damage = dmg;
            MakeHitbox();
            //xDeviation and xVariance - one is a whole number, the other narrows those whole numbers to a smaller range.
            float xDeviation = game.Ran.Next(-xD, xD) * xV + shooterSpeed.X * 0.25f; //arbitrary values for now.
            float yDeviation = game.Ran.Next(-yD, yD) * yV + shooterSpeed.Y * 0.5f; //This should represent the projectile's mass, how much of the shooter's energy is transferred, but... 
            Speed = new Vector2(xDeviation, baseSpeed + yDeviation);

        }

        public override void Behaviour(Game1 game)
        {
            if (deleteMe)
            {
                if (game.EnemyProjectiles.Contains(this)) 
                    game.EnemyProjectiles.Remove(this);
                if (game.FriendlyProjectiles.Contains(this))
                    game.FriendlyProjectiles.Remove(this);
            }
            Move();
            UpdateHitbox();
        }  
        

        // CHECKING COLLISIONS
        public void ChecksFriendlyVersion(Game1 game)
        {
            if (OutsideBorder(game))
                game.FriendlyProjectiles.Remove(this);
            CheckCollisionsWithEnemies(game.Enemies);
            /*//deletion if we're outside
            if (OutsideBorder(game))
            {
                if (game.FriendlyProjectiles.Contains(this))
                    game.FriendlyProjectiles.Remove(this);
                else //assumes that we're in Enemies if we're not in Friendlies. This may fail.
                    game.EnemyProjectiles.Remove(this);
            }


            if (game.FriendlyProjectiles.Contains(this)) //maybe we should have alignment...
                CheckCollisions(game.Enemies);
            else
                CheckCollisionWithPlayer(game.Player);*/
        }

        public void ChecksEnemyVersion(Game1 game)
        {
            //deletion if we're outside
            if (OutsideBorder(game))
                game.EnemyProjectiles.Remove(this);          
            CheckCollisionWithPlayer(game.Player);
        }

        public void CheckCollisionsWithEnemies(List<Ship> targets)
        {
            foreach (Enemy t in targets)
            {
                if (Hitbox.Intersects(t.Hitbox))
                {
                    Hit(t);
                }
            }
        }

        public void CheckCollisionWithPlayer(Ship player)
        {            
            if (Hitbox.Intersects(player.Hitbox))
            {
                Hit(player);
            }            
        }

        // HITTING STUFF
        //First we inform Something that it was hit, and by what.
        //That something handles being hit, and tells the bullet what it now should do.
        //Be deleted, bounce, split into new projectiles, and so on.

        //but for now we just delete ourselves after a hit.
        public void Hit(Ship target)
        {
            target.HandleBeingHit(this);
        }
        public void BeAffectedByThingHit(bool deleteAfterCollision)
        {
            if (deleteAfterCollision)
                deleteMe = true; //We will be deleted on the next Behavior() tick.
            //Done this way so we don't need to juggle game between the methods.
        }        
    }    
}

/*namespace ettEgetSpel
{ //Primitive projectiles

    public class SimpleProjectile : PhysicalObject
    {
        public SimpleProjectile(PhysicalObject shooter, float speed, Texture2D texture, Game1 game, int deviationX, int deviationY)
        {
            Texture = texture;
            Position = shooter.Position - shooter.Speed;
            Speed = new Vector2(game.Ran.Next(-deviationX, deviationX) * 0.01f, speed - game.Ran.Next(-deviationY, deviationY) * 0.01f);
            //game.Everything.Add(this);
        }

        public override void Behaviour(Game1 game)
        {
            base.Behaviour(game);
        }
    }
}*/

/*public BulletSpray(Vector2 pos, Game1 game,Vector2 shooterSpeed, bool invertDirection, string faction)
        {
            Allegiance = faction;
            Position = pos;
            Texture = ClassTexture;
            Speed = new Vector2(game.Ran.Next(-4, 4) * 0.03f, (-2 + game.Ran.Next(-1, 1) * 0.01f) * (invertDirection ? -1.5f : 1)) + shooterSpeed;
            //Speed = new Vector2(game.Ran.Next(-(int)Deviation.X, (int)Deviation.X) * 0.01f, game.Ran.Next(-(int)Deviation.Y, (int)Deviation.Y) * 0.1f - 3);
        }
newtonian projectile
*/

/*public class BulletSpray : Projectile
{
    public static Texture2D ClassTexture;
    
    public BulletSpray(Vector2 pos, Game1 game, bool invertDirection, string faction) 
    {
        Allegiance = faction;
        Position = pos;
        Texture = ClassTexture;
        Speed = new Vector2(game.Ran.Next(-4,4) * 0.03f, (-2 + game.Ran.Next(-1,1) * 0.01f) * (invertDirection ? -1.5f : 1));
        //Speed = new Vector2(game.Ran.Next(-(int)Deviation.X, (int)Deviation.X) * 0.01f, game.Ran.Next(-(int)Deviation.Y, (int)Deviation.Y) * 0.1f - 3);
    }

    //Newtonian, affected by shooter speed.
    public BulletSpray(Vector2 pos, Game1 game,Vector2 shooterSpeed, bool invertDirection, string faction)
    {
        Allegiance = faction;
        Position = pos; Position.Y += shooterSpeed.Y;
        Texture = ClassTexture;
        Speed = new Vector2(game.Ran.Next(-4, 4) * 0.01f + shooterSpeed.X * 0.2f, (-4 + game.Ran.Next(-1, 1) * 0.01f + shooterSpeed.Y * 0.5f) * (invertDirection ? -1.5f : 1));
    }        
}*/

/*
    public class SteelSabot : Projectile
    {
        public static Texture2D ClassTexture;
        public SteelSabot(Vector2 position, Vector2 shooterSpeed, Game1 game, Vector2 Deviation)
        {
            Texture = ClassTexture;
            Position = position + shooterSpeed;
            Speed = new Vector2(Deviation.X, -8 + Deviation.Y);
        }
        public override void Behaviour(Game1 game)
        {
            Move();
            UpdateHitbox();
            //Detection for being outside the border has to be done in Game. Why?
        }
    }
        

    public class Firemode //Should probably be individual for each entity that shoots.
    {
        public PhysicalObject Shooter;
        public static Projectile P; //  **Static because all instances of a firemode will shoot the same thing...
        //Actually, this can be any PhysicalObject, right?
        //but wait, how do I put a whole class here? I.E. we say it shoots pink bullets to a subclass and now "new P" means "new pink bullet".
        public static int Firerate; //  ** ...and have the same firerate...
        // ** ...But won't have the same frames since shooting.
        private int framesSinceShooting = 0; //Private because why not? If something breaks because of it, that's experience we can use.
        public Vector2 Deviation; //A set of values that get added to speed.
        // Formula: add a vector (Ran(-X, X) * xFactor, Ran(-Y, Y) * yFactor) to speed.
        public int xConstant { get; set; }
        public int yConstant { get; set; }
        public float xFactor { get; set; }
        public float yFactor { get; set; }
        //What I'm looking for is a way to "construct classes" - we tell the CLASS "hey, your field has this value" once,
        // rather than telling the OBJECT the same. Maybe we can do that with a method in initialize()?

        public virtual void TryFiring(Game1 game)
        {
            //Conditions for firing here.
            if (framesSinceShooting == Firerate)
            {
                framesSinceShooting = 0;
                Fire(game);
            }
            framesSinceShooting++;
        }
        public virtual void Fire(Game1 game)
        {
            Deviation = new Vector2(game.Ran.Next(-xConstant, xConstant) * xFactor, game.Ran.Next(-yConstant, yConstant) * yFactor);
        }
    }

    public class FullAuto : Firemode
    {        
        public FullAuto(PhysicalObject shooter) 
        {
            //FullAuto.P = BulletSpray; //???
            Shooter = shooter;
            FullAuto.Firerate = 15;
            xConstant = 4;
            xFactor = 0.03f;
            yConstant = 1;
            yFactor = 0.01f;
        }

        public override void Fire(Game1 game)
        {
            base.Fire(game);
            game.Everything.Add(new BulletSpray(Shooter.Position, game, Deviation));
        }
    }

    public class SlowSniper : Firemode
    {

        public SlowSniper(PhysicalObject shooter)
        {
            Shooter = shooter;
            SlowSniper.Firerate = 15;
            xConstant = 4;
            xFactor = 0.01f;
            yConstant = 1;
            yFactor = 0;
        }
        public override void Fire(Game1 game)
        {
            base.Fire(game);
            game.Everything.Add(new SteelSabot(Shooter.Position, Shooter.Speed, game, Deviation));
        }
    }
    */