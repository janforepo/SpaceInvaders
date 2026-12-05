using R = Raylib_cs.Raylib;
using Raylib_cs;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Reflection.Metadata.Ecma335;
using System.Numerics;

class GameWindow
{
    public static int FPS = 60;
    public static void Main()
    {
        int gameWindowX = 800;
        int gameWindowY = 600;
        int textWidth = 100;

        R.InitWindow(gameWindowX, gameWindowY, "Space Invaders");

        R.SetTargetFPS(FPS);
        int spawnTimer = 0;
        Random random = new Random();
        int spawnInterval = random.Next(2, 6) * FPS;
        Texture2D playerTexture = R.LoadTexture("images/player.png");
        Texture2D playerShootAnimation = R.LoadTexture("images/player_animation.png");
        Texture2D rocketTexture = R.LoadTexture("images/rocket.png");
        Texture2D enemyTexture = R.LoadTexture("images/enemy.png");
        Texture2D enemyShootAnimation = R.LoadTexture("images/enemy_animation.png");
        Rocket.SetTexture(rocketTexture);
        Enemy.SetTexture(enemyTexture);
        Enemy.SetSpriteSheet(enemyShootAnimation);

        Player player = new Player(gameWindowX, gameWindowY, playerTexture, playerShootAnimation);
        List<Rocket> rockets = new List<Rocket>();
        List<Enemy> enemies = new List<Enemy>();
        List<Rocket> enemyRockets = new List<Rocket>();
        List<FloatingText> floatingTexts = new List<FloatingText>();


        while (!R.WindowShouldClose())
        {
            R.BeginDrawing();
            R.ClearBackground(Color.Black);
            R.DrawText($"Health: {player.GetHealth()}", 10, 10, 20, Color.White);
            R.DrawText($"Score: {player.getScore()}", gameWindowX - textWidth, 10, 20, Color.White);

            if (player.GetHealth() > 0)
            {
                player.Move();
                player.Draw();
                player.AddShootTimer();
                if (player.GetShootTimer() >= 0.5 * FPS)
                {
                    if (R.IsKeyPressed(KeyboardKey.Space) || R.IsMouseButtonPressed(MouseButton.Left))
                    {
                        player.ResetShootTimer();
                        rockets.Add(player.Shoot());
                    }
                }

                spawnTimer++;
                if (spawnTimer >= spawnInterval)
                {
                    enemies.Add(new Enemy(gameWindowX));

                    spawnTimer = 0;
                    spawnInterval = random.Next(3, 9) * FPS;
                }

                foreach (var enemy in enemies)
                {

                    Rocket? newRocket = enemy.TryShoot();
                    if (newRocket != null)
                    {
                        enemyRockets.Add(newRocket);
                    }
                    enemy.Move();
                    enemy.Draw();
                }
                foreach (var rocket in enemyRockets)
                {
                    rocket.Move();
                    rocket.Draw();
                }

                foreach (var rocket in rockets)
                {
                    rocket.Move();
                    rocket.Draw();
                }

                enemies.RemoveAll(r => r.IsOutOfBounds(gameWindowY));

                rockets.RemoveAll(r => r.IsUpOutOfBounds(gameWindowY));
                enemyRockets.RemoveAll(r => r.IsDownOutOfBounds(gameWindowY));

                // Kolize střel hráče a nepřátelských střel
                for (int i = 0; i < rockets.Count; i++)
                {
                    for (int j = 0; j < enemyRockets.Count; j++)
                    {
                        if (rockets[i].CollidesWith(enemyRockets[j]))
                        {
                            rockets.RemoveAt(i);
                            enemyRockets.RemoveAt(j);
                            break;
                        }
                    }
                }

                // Kolize střel hráče a nepřátel
                foreach (var playerRocket in rockets.ToList())
                {
                    foreach (var enemy in enemies.ToList())
                    {
                        if (playerRocket.CollidesWith(enemy))
                        {
                            int currentHealth = enemy.GetHealth();

                            int actualDamage = Math.Min(playerRocket.GetDamage(), currentHealth);

                            enemy.TakeDamage(actualDamage);
                            rockets.Remove(playerRocket);

                            floatingTexts.Add(new FloatingText(enemy.GetX() + enemy.GetWidth() / 2, enemy.GetY(), $"-{actualDamage}", Color.Yellow, 3 * FPS));

                            if (enemy.IsDead())
                            {
                                enemies.Remove(enemy);
                                player.AddScore();
                            }
                            break;
                        }
                    }
                }

                // Kolize nepřátelských střel a hráče
                foreach (var enemyRocket in enemyRockets.ToList())
                {
                    bool hit = false;
                    foreach (var rocketBox in enemyRocket.GetHitboxes())
                    {
                        foreach (var playerHitbox in player.GetHitboxes())
                        {
                            if (R.CheckCollisionRecs(rocketBox, playerHitbox))
                            {
                                hit = true;
                                break;
                            }
                        }
                        if (hit) break;
                    }

                    if (hit)
                    {
                        enemyRockets.Remove(enemyRocket);
                        int currentPlayerHealth = player.GetHealth();
                        int actualDamage = Math.Min(enemyRocket.GetDamage(), currentPlayerHealth);
                        player.TakeDamage(actualDamage);

                        floatingTexts.Add(new FloatingText(player.GetX() + player.GetWidth() / 2, player.GetY(), $"-{actualDamage}", Color.Red, 3 * FPS));
                        break;
                    }
                }
                // Kolize nepřátel a hráče
                foreach (var enemy in enemies.ToList())
                {
                    bool hit = false;
                    foreach (var enemyHitbox in enemy.GetHitboxes())
                    {
                        foreach (var playerHitbox in player.GetHitboxes())
                        {
                            if (R.CheckCollisionRecs(enemyHitbox, playerHitbox))
                            {
                                hit = true;
                                break;
                            }
                        }
                        if (hit) break;
                    }

                    if (hit)
                    {
                        int playerHealth = player.GetHealth();
                        int enemyHealth = enemy.GetHealth();

                        int playerActualDamage = Math.Min(enemy.GetDamage(), playerHealth);
                        int enemyActualDamage = Math.Min(player.GetDamage(), enemyHealth);

                        player.TakeDamage(playerActualDamage);
                        enemy.TakeDamage(enemyActualDamage);

                        floatingTexts.Add(new FloatingText(player.GetX() + player.GetWidth() / 2, player.GetY(), $"-{playerActualDamage}", Color.Red, 3 * FPS));
                        floatingTexts.Add(new FloatingText(enemy.GetX() + enemy.GetWidth() / 2, enemy.GetY(), $"-{enemyActualDamage}", Color.Yellow, 3 * FPS));

                        if (enemy.IsDead())
                        {
                            player.AddScore();
                            enemies.Remove(enemy);
                        }
                        break;
                    }
                }
            }

            else
            {
                R.DrawText("Game Over", gameWindowX / 2 - 100, gameWindowY / 2 - 20, 40, Color.Red);
            }

            foreach (var ft in floatingTexts.ToList())
            {
                ft.Update();
                ft.Draw();
            }

            floatingTexts.RemoveAll(ft => ft.IsExpired());


            R.EndDrawing();
        }

        R.CloseWindow();
    }
}

public class Player
{
    private int x;
    private int y;
    private int width = 45;
    private int height = 90;
    private int speed = 5;
    private int windowWidth;
    private int windowHeight;
    private int health = 100;
    private int collisionDamage = 100;
    private int score = 0;
    private int shootTimer = 0;
    private Texture2D texture;
    private Texture2D shootAnimation;
    private bool isShooting = false;
    private int shootAnimFrame = 0;
    private int shootAnimTimer = 0;

    public Player(int gameWindowX, int gameWindowY, Texture2D loadedTexture, Texture2D loadedShootAnimation)
    {
        x = gameWindowX / 2 - width / 2;
        y = gameWindowY - 2 * height;
        windowWidth = gameWindowX;
        windowHeight = gameWindowY;
        texture = loadedTexture;
        shootAnimation = loadedShootAnimation;
    }

    public int GetDamage()
    {
        return collisionDamage;
    }

    public int getScore()
    {
        return score;
    }

    public void AddScore()
    {
        score++;
    }

    public int GetHealth()
    {
        return health;
    }

    public void TakeDamage(int amount)
    {
        health -= amount;
        if (health < 0) health = 0;
    }

    public Rectangle GetRectangle()
    {
        return new Rectangle(x, y, width, height);
    }

    public List<Rectangle> GetHitboxes()
    {
        return new List<Rectangle>
        {
            // 1. Hlavní trup a špička (užší a posunutá víc do středu)
            new Rectangle(x + width * 0.35f, y + height * 0.1f, width * 0.3f, height * 0.5f),

            // 2. Levé křídlo (zúžené, aby nebralo prázdno okolo)
            new Rectangle(x + width * 0.05f, y + height * 0.45f, width * 0.3f, height * 0.25f),

            // 3. Pravé křídlo (zúžené)
            new Rectangle(x + width * 0.65f, y + height * 0.45f, width * 0.3f, height * 0.25f),

            // 4. Spodní část / motory (menší čtverec uprostřed)
            new Rectangle(x + width * 0.35f, y + height * 0.6f, width * 0.3f, height * 0.3f)
        };
    }

    public int GetShootTimer()
    {
        return shootTimer;
    }

    public void AddShootTimer()
    {
        shootTimer++;
    }

    public void ResetShootTimer()
    {
        shootTimer = 0;
    }

    public void Move()
    {
        if ((R.IsKeyDown(KeyboardKey.Right) || R.IsKeyDown(KeyboardKey.D)) && x < windowWidth - width)
        {
            x += speed;
        }

        if ((R.IsKeyDown(KeyboardKey.Left) || R.IsKeyDown(KeyboardKey.A)) && x > 0)
        {
            x -= speed;
        }

        if ((R.IsKeyDown(KeyboardKey.Up) || R.IsKeyDown(KeyboardKey.W)) && y > 0)
        {
            y -= speed;
        }

        if ((R.IsKeyDown(KeyboardKey.Down) || R.IsKeyDown(KeyboardKey.S)) && y < windowHeight - height)
        {
            y += speed;
        }
        if (isShooting)
        {
            shootAnimTimer++;
            if (shootAnimTimer >= 6)
            {
                shootAnimTimer = 0;
                shootAnimFrame++;
                if (shootAnimFrame >= 5)
                {
                    shootAnimFrame = 0;
                    isShooting = false;
                }
            }
        }
    }

    public void Draw()
    {
        Rectangle destRec = new Rectangle(x, y, width, height);
        Vector2 origin = new Vector2(0, 0);

        if (isShooting)
        {
            int cols = 3;
            int rows = 2;
            int frameWidth = shootAnimation.Width / cols;   // 2160 / 3 = 720
            int frameHeight = shootAnimation.Height / rows;  // 2912 / 2 = 1456

            int currentCol = shootAnimFrame % cols;
            int currentRow = shootAnimFrame / cols;

            Rectangle sourceRec = new Rectangle(
                currentCol * frameWidth,
                currentRow * frameHeight,
                frameWidth,
                frameHeight
            );

            R.DrawTexturePro(shootAnimation, sourceRec, destRec, origin, 0f, Color.White);
        }
        else
        {
            Rectangle sourceRec = new Rectangle(0, 0, texture.Width, texture.Height);

            R.DrawTexturePro(texture, sourceRec, destRec, origin, 0f, Color.White);
        }
    }

    public Rocket Shoot()
    {
        isShooting = true;
        shootAnimTimer = 0;
        shootAnimFrame = 0;

        return new Rocket(this);
    }

    public int GetX()
    {
        return x;
    }

    public int GetY()
    {
        return y;
    }

    public int GetWidth()
    {
        return width;
    }
}


public class Rocket
{
    private int x;
    private int y;
    private int drawWidth = 30;
    private int drawHeight = 60;
    private int speed;
    private int damage;
    private static Texture2D texture;
    private int animFrame = 0;
    private int animTimer = 0;

    // Konstruktor – nastaví počáteční souřadnice při vytvoření střely
    public Rocket(int startX, int startY)
    {
        x = startX;
        y = startY;
    }

    public static void SetTexture(Texture2D loadedTexture)
    {
        texture = loadedTexture;
    }

    public Rocket(Player player)
    {
        x = player.GetX() + (player.GetWidth() / 2) - (drawWidth / 2); // Střela se objeví uprostřed hráče
        y = player.GetY();
        speed = -10;
        damage = 20;
    }

    public Rocket(Enemy enemy)
    {
        x = enemy.GetX() + (enemy.GetWidth() / 2) - (drawWidth / 2); // Střela se objeví uprostřed nepřítele
        y = enemy.GetY();
        speed = 7;
        damage = 20;
    }

    // Pohyb střely směrem vzhůru
    public void Move()
    {
        y += speed;

        animTimer++;
        if (animTimer >= 6)
        {
            animTimer = 0;
            animFrame++;
            if (animFrame >= 4)
            {
                animFrame = 0;
            }
        }
    }

    // Vykreslení střely na obrazovku
    public void Draw()
    {
        int cols = 2;
        int rows = 2;
        int frameWidth = texture.Width / cols;
        int frameHeight = texture.Height / rows;

        int currentCol = animFrame % cols;
        int currentRow = animFrame / cols;

        float srcX = currentCol * frameWidth;
        float srcY = currentRow * frameHeight;
        float srcHeight = frameHeight;

        if (speed > 0)
        {
            srcY += frameHeight; // Posuneme se na spodní okraj snímku
            srcHeight = -frameHeight; // Záporná výška obrázek převrátí
        }

        Rectangle sourceRec = new Rectangle(srcX, srcY, frameWidth, srcHeight);

        Rectangle destRec = new Rectangle(x, y, drawWidth, drawHeight);
        Vector2 origin = new Vector2(0, 0);

        R.DrawTexturePro(texture, sourceRec, destRec, origin, 0f, Color.White);
    }

    public bool IsUpOutOfBounds(int gameWindowY)
    {
        return y < -drawHeight;
    }

    public bool IsDownOutOfBounds(int gameWindowY)
    {
        return y > gameWindowY;
    }

    public int GetDamage()
    {
        return damage;
    }

    public List<Rectangle> GetHitboxes()
    {
        return new List<Rectangle>
    {
        // 1. Hlavní trup a špička (středová svislá část)
        new Rectangle(x + drawWidth * 0.3f, y, drawWidth * 0.4f, drawHeight * 0.65f),

        // 2. Horní pás křídel
        new Rectangle(x, y + drawHeight * 0.5f, drawWidth, drawHeight * 0.2f),

        // 3. Spodní pás křídel
        new Rectangle(x, y + drawHeight * 0.65f, drawWidth, drawHeight * 0.2f)
    };
    }

    public bool CollidesWith(Rocket other)
    {
        foreach (var box1 in this.GetHitboxes())
        {
            foreach (var box2 in other.GetHitboxes())
            {
                if (R.CheckCollisionRecs(box1, box2))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public bool CollidesWith(Enemy enemy)
    {
        foreach (var rocketBox in this.GetHitboxes())
        {
            foreach (var enemyBox in enemy.GetHitboxes())
            {
                if (R.CheckCollisionRecs(rocketBox, enemyBox))
                {
                    return true;
                }
            }
        }
        return false;
    }
}

public class Enemy
{
    private int x;
    private int y;
    private int width = 75;
    private int height = 75;
    private int speed = 2;
    private int shootTimer = 0;
    private int collisionDamage = 50;
    private int health = 25;
    private float shootInterval;
    private static Texture2D texture;
    private static Texture2D spriteSheet;
    private bool isShooting = false;
    private int shootAnimFrame = 0;
    private int shootAnimTimer = 0;
    private Random random = new Random();

    public Enemy(int gameWindowX)
    {
        x = random.Next(0, gameWindowX - width);
        y = -height;
        shootInterval = random.Next(1, 3) * GameWindow.FPS;
    }

    public static void SetTexture(Texture2D loadedTexture)
    {
        texture = loadedTexture;
    }

    public static void SetSpriteSheet(Texture2D loadedSpriteSheet)
    {
        spriteSheet = loadedSpriteSheet;
    }

    public bool IsDead()
    {
        return health <= 0;
    }

    public void TakeDamage(int amount)
    {
        health -= amount;
        if (health < 0) health = 0;
    }

    public int GetDamage()
    {
        return collisionDamage;
    }

    public int GetHealth()
    {
        return health;
    }

    public List<Rectangle> GetHitboxes()
    {
        return new List<Rectangle>
    {
        // 1. Levé křídlo (zkrácená výška, ať netrčí)
        new Rectangle(x, y + height * 0.2f, width * 0.35f, height * 0.45f),

        // 2. Pravé křídlo (zkrácená výška)
        new Rectangle(x + width * 0.65f, y + height * 0.2f, width * 0.35f, height * 0.45f),

        // 3. Kokpit
        new Rectangle(x + width * 0.35f, y + height * 0.15f, width * 0.3f, height * 0.35f),

        // 4. Spodní část / trup (zkráceno, aby nezasahovala za motory)
        new Rectangle(x + width * 0.35f, y + height * 0.45f, width * 0.3f, height * 0.4f)
    };
    }

    public void Move()
    {
        y += speed;
        if (isShooting)
        {
            shootAnimTimer++;
            if (shootAnimTimer >= 6)
            {
                shootAnimTimer = 0;
                shootAnimFrame++;
                if (shootAnimFrame >= 5)
                {
                    shootAnimFrame = 0;
                    isShooting = false;
                }
            }
        }
    }

    public void Draw()
    {
        Rectangle destRec = new Rectangle(x, y, width, height);
        Vector2 origin = new Vector2(0, 0);

        if (isShooting)
        {
            int cols = 3;
            int rows = 2;
            int frameWidth = spriteSheet.Width / cols;
            int frameHeight = spriteSheet.Height / rows;

            int currentCol = shootAnimFrame % cols;
            int currentRow = shootAnimFrame / cols;

            // Začneme nahoře na daném řádku a dáme zápornou výšku
            float srcX = currentCol * frameWidth;
            float srcY = currentRow * frameHeight;
            float srcHeight = -frameHeight;

            Rectangle sourceRec = new Rectangle(srcX, srcY, frameWidth, srcHeight);
            R.DrawTexturePro(spriteSheet, sourceRec, destRec, origin, 0f, Color.White);
        }
        else
        {
            // Začneme nahoře na textuře a dáme zápornou výšku
            Rectangle sourceRec = new Rectangle(0, 0, texture.Width, -texture.Height);
            R.DrawTexturePro(texture, sourceRec, destRec, origin, 0f, Color.White);
        }
    }

    public Rectangle GetRectangle()
    {
        return new Rectangle(x, y, width, height);
    }

    public Rocket? TryShoot()
    {
        shootTimer++;
        if (shootTimer >= shootInterval)
        {
            shootTimer = 0;
            shootInterval = random.Next(1, 3) * GameWindow.FPS;

            isShooting = true;
            shootAnimTimer = 0;
            shootAnimFrame = 0;

            return new Rocket(this);
        }
        return null;
    }

    public bool IsOutOfBounds(int gameWindowY)
    {
        return y > gameWindowY;
    }

    public int GetX()
    {
        return x;
    }

    public int GetY()
    {
        return y;
    }

    public int GetWidth()
    {
        return width;
    }

}

public class FloatingText
{
    private float x;
    private float y;
    private string text;
    private Color baseColor;
    private int maxDuration;
    private int duration;

    public FloatingText(float startX, float startY, string message, Color textColor, int durationFrames)
    {
        x = startX;
        y = startY;
        text = message;
        baseColor = textColor;
        maxDuration = durationFrames;
        duration = durationFrames;
    }

    public void Update()
    {
        y -= 1f;
        duration--;
    }

    public void Draw()
    {
        float progress = (float)duration / maxDuration;
        byte alpha = (byte)(progress * 255);

        Color fadedColor = new Color(baseColor.R, baseColor.G, baseColor.B, alpha);
        R.DrawText(text, (int)x, (int)y, 20, fadedColor);
    }

    public bool IsExpired()
    {
        return duration <= 0;
    }
}