using DBProject.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;

namespace DBProject
{
    //כל הפעולות על מסד הנתונים של המשחק (SQLite). רק השרת משתמש במחלקה הזאת.
    //מסד הנתונים הוא הקובץ BrainFreeze.db בתיקייה של השרת, ויש בו 6 טבלאות:
    //User - המשתמשים, GameData - נתוני המשחק של כל משתמש, UserLevel - הזמן הכי טוב של כל משתמש בכל שלב שניצח,
    //Maps - המפות שהמשתמשים בנו בבונה השלבים, Product - המוצרים בחנות, UserProduct - מה כל משתמש קנה
    public static class DataBase
    {
        static string path = Path.Combine(AppContext.BaseDirectory, "BrainFreeze.db"); //הקובץ נמצא ליד קובץ ההרצה של השרת

        //פותחת חיבור לקובץ של מסד הנתונים
        static SqliteConnection Open()
        {
            SqliteConnection connection = new SqliteConnection("Filename=" + path);
            connection.Open();
            return connection;
        }

        //יוצרת את הטבלאות אם הן עוד לא קיימות (השרת קורא לה פעם אחת כשהוא מתחיל)
        public static void CreateTables()
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    "CREATE TABLE IF NOT EXISTS User (" +
                    "UserId INTEGER PRIMARY KEY AUTOINCREMENT, " +
                    "UserName TEXT NOT NULL UNIQUE, " +
                    "UserPassword TEXT NOT NULL, " +
                    "UserMail TEXT NOT NULL);" +

                    "CREATE TABLE IF NOT EXISTS Product (" +
                    "ProductId INTEGER PRIMARY KEY, " +
                    "ProductName TEXT NOT NULL, " +
                    "ProductPrice INTEGER NOT NULL);" +

                    "CREATE TABLE IF NOT EXISTS GameData (" +
                    "UserId INTEGER PRIMARY KEY REFERENCES User(UserId), " +
                    "MaxLevel INTEGER NOT NULL, " +
                    "Money INTEGER NOT NULL, " +
                    "CurrentCharacterId INTEGER NOT NULL REFERENCES Product(ProductId), " +
                    "CurrentBackgroundId INTEGER NOT NULL REFERENCES Product(ProductId));" +

                    "CREATE TABLE IF NOT EXISTS UserProduct (" +
                    "UserId INTEGER NOT NULL REFERENCES User(UserId), " +
                    "ProductId INTEGER NOT NULL REFERENCES Product(ProductId), " +
                    "PRIMARY KEY (UserId, ProductId));" +

                    "CREATE TABLE IF NOT EXISTS UserLevel (" +
                    "UserId INTEGER NOT NULL REFERENCES User(UserId), " +
                    "LevelNumber INTEGER NOT NULL, " +
                    "BestTime INTEGER NOT NULL, " +
                    "PRIMARY KEY (UserId, LevelNumber));" +

                    "CREATE TABLE IF NOT EXISTS Maps (" +
                    "MapId INTEGER PRIMARY KEY AUTOINCREMENT, " +
                    "UserId INTEGER NOT NULL REFERENCES User(UserId), " +
                    "MapName TEXT NOT NULL, " +
                    "Goal TEXT NOT NULL, " +
                    "MapText TEXT NOT NULL);";
                command.ExecuteNonQuery();

                //הטבלה Product מתמלאת מרשימת המוצרים (Products.All). מוצר שכבר קיים מתעדכן, למשל אם המחיר השתנה
                foreach (Product product in Products.All)
                {
                    SqliteCommand insert = connection.CreateCommand();
                    insert.CommandText = "INSERT OR REPLACE INTO Product (ProductId, ProductName, ProductPrice) VALUES (@id, @name, @price)";
                    insert.Parameters.AddWithValue("@id", product.ProductId);
                    insert.Parameters.AddWithValue("@name", product.ProductName);
                    insert.Parameters.AddWithValue("@price", product.ProductPrice);
                    insert.ExecuteNonQuery();
                }
            }
        }

        //מחזירה את המספרים של המוצרים שהמשתמש קנה (מהטבלה UserProduct)
        public static List<int> GetOwnedProducts(int userId)
        {
            List<int> owned = new List<int>();
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT ProductId FROM UserProduct WHERE UserId = @id";
                command.Parameters.AddWithValue("@id", userId);
                SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                    owned.Add(reader.GetInt32(0));
            }
            return owned;
        }

        //שומרת שהמשתמש קנה מוצר (שורה חדשה בטבלה UserProduct)
        public static void AddUserProduct(int userId, int productId)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "INSERT OR IGNORE INTO UserProduct (UserId, ProductId) VALUES (@userId, @productId)";
                command.Parameters.AddWithValue("@userId", userId);
                command.Parameters.AddWithValue("@productId", productId);
                command.ExecuteNonQuery();
            }
        }

        //מחזירה את כל המפות שהמשתמשים בנו, עם שם הבונה, מהחדשה לישנה
        public static List<Map> GetMaps()
        {
            List<Map> maps = new List<Map>();
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    "SELECT MapId, Maps.UserId, UserName, MapName, Goal, MapText " +
                    "FROM Maps JOIN User ON Maps.UserId = User.UserId " +
                    "ORDER BY MapId DESC";

                SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    Map map = new Map();
                    map.MapId = reader.GetInt32(0);
                    map.UserId = reader.GetInt32(1);
                    map.Creator = reader.GetString(2);
                    map.MapName = reader.GetString(3);
                    map.Goal = reader.GetString(4);
                    map.MapText = reader.GetString(5);
                    maps.Add(map);
                }
            }
            return maps;
        }

        //מחזירה את מספר המשתמש שבנה את המפה, או 0 אם אין מפה כזאת (השרת בודק בעזרתה מי מותר לו לשנות אותה)
        public static int GetMapOwner(int mapId)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT UserId FROM Maps WHERE MapId = @mapId";
                command.Parameters.AddWithValue("@mapId", mapId);
                object owner = command.ExecuteScalar(); //null אם לא נמצאה שורה
                if (owner == null)
                    return 0;
                return Convert.ToInt32(owner);
            }
        }

        //מוסיפה מפה חדשה (MapId = 0), או מעדכנת מפה קיימת
        public static void SaveMap(Map map)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                if (map.MapId == 0)
                    command.CommandText = "INSERT INTO Maps (UserId, MapName, Goal, MapText) VALUES (@userId, @name, @goal, @text)";
                else
                    command.CommandText = "UPDATE Maps SET MapName = @name, Goal = @goal, MapText = @text WHERE MapId = @mapId";
                command.Parameters.AddWithValue("@userId", map.UserId);
                command.Parameters.AddWithValue("@name", map.MapName);
                command.Parameters.AddWithValue("@goal", map.Goal);
                command.Parameters.AddWithValue("@text", map.MapText);
                command.Parameters.AddWithValue("@mapId", map.MapId);
                command.ExecuteNonQuery();
            }
        }

        //מוחקת מפה
        public static void DeleteMap(int mapId)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "DELETE FROM Maps WHERE MapId = @mapId";
                command.Parameters.AddWithValue("@mapId", mapId);
                command.ExecuteNonQuery();
            }
        }

        //בודקת אם כבר יש משתמש עם השם הזה
        public static bool UserExists(string userName)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM User WHERE UserName = @name";
                command.Parameters.AddWithValue("@name", userName);
                long count = (long)command.ExecuteScalar(); //כמה משתמשים נמצאו
                return count > 0;
            }
        }

        //מוסיפה משתמש חדש, ונתוני משחק עם ערכי ההתחלה: שלב 1 פתוח, 0 מטבעות, הדמות וניל והרקע קרח
        public static void AddUser(string userName, string password, string mail)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                //last_insert_rowid() הוא המספר ש-SQLite נתן עכשיו למשתמש החדש
                command.CommandText =
                    "INSERT INTO User (UserName, UserPassword, UserMail) VALUES (@name, @password, @mail);" +
                    "INSERT INTO GameData (UserId, MaxLevel, Money, CurrentCharacterId, CurrentBackgroundId) VALUES (last_insert_rowid(), 1, 0, 1, 4);";
                command.Parameters.AddWithValue("@name", userName);
                command.Parameters.AddWithValue("@password", password);
                command.Parameters.AddWithValue("@mail", mail);
                command.ExecuteNonQuery();
            }
        }

        //מחפשת משתמש עם השם והסיסמה האלה.
        //מחזירה את המשתמש יחד עם נתוני המשחק שלו, או null אם השם או הסיסמה לא נכונים
        public static User Login(string userName, string password)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    "SELECT User.UserId, UserName, UserPassword, UserMail, MaxLevel, Money, CurrentCharacterId, CurrentBackgroundId " +
                    "FROM User JOIN GameData ON User.UserId = GameData.UserId " +
                    "WHERE UserName = @name AND UserPassword = @password";
                command.Parameters.AddWithValue("@name", userName);
                command.Parameters.AddWithValue("@password", password);

                SqliteDataReader reader = command.ExecuteReader();
                if (!reader.Read())
                    return null; //אין משתמש כזה

                User user = new User();
                user.UserId = reader.GetInt32(0);
                user.UserName = reader.GetString(1);
                user.UserPassword = reader.GetString(2);
                user.UserMail = reader.GetString(3);

                user.GameData = new GameData();
                user.GameData.UserId = user.UserId;
                user.GameData.MaxLevel = reader.GetInt32(4);
                user.GameData.Money = reader.GetInt32(5);
                user.GameData.CurrentCharacterId = reader.GetInt32(6);
                user.GameData.CurrentBackgroundId = reader.GetInt32(7);
                return user;
            }
        }

        //מחזירה את הסיסמה הנוכחית של המשתמש עם השם והאימייל האלה, או null אם אין משתמש כזה
        //(השרת בודק בעזרתה שהסיסמה החדשה שונה מהקודמת)
        public static string GetPassword(string userName, string mail)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "SELECT UserPassword FROM User WHERE UserName = @name AND UserMail = @mail";
                command.Parameters.AddWithValue("@name", userName);
                command.Parameters.AddWithValue("@mail", mail);
                object password = command.ExecuteScalar(); //null אם לא נמצאה שורה
                if (password == null)
                    return null;
                return password.ToString();
            }
        }

        //מחליפה את הסיסמה, אבל רק אם שם המשתמש והאימייל שייכים לאותו משתמש.
        //מחזירה true אם הסיסמה הוחלפה
        public static bool ResetPassword(string userName, string mail, string newPassword)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "UPDATE User SET UserPassword = @password WHERE UserName = @name AND UserMail = @mail";
                command.Parameters.AddWithValue("@password", newPassword);
                command.Parameters.AddWithValue("@name", userName);
                command.Parameters.AddWithValue("@mail", mail);
                int changed = command.ExecuteNonQuery(); //כמה שורות השתנו
                return changed > 0;
            }
        }

        //שומרת את נתוני המשחק של השחקן (השלבים הפתוחים, המטבעות, והדמות והרקע שבחר)
        public static void SaveGameData(GameData gameData)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "UPDATE GameData SET MaxLevel = @maxLevel, Money = @money, CurrentCharacterId = @character, CurrentBackgroundId = @background WHERE UserId = @id";
                command.Parameters.AddWithValue("@maxLevel", gameData.MaxLevel);
                command.Parameters.AddWithValue("@money", gameData.Money);
                command.Parameters.AddWithValue("@character", gameData.CurrentCharacterId);
                command.Parameters.AddWithValue("@background", gameData.CurrentBackgroundId);
                command.Parameters.AddWithValue("@id", gameData.UserId);
                command.ExecuteNonQuery();
            }
        }

        //שומרת את הזמן של שלב שהשחקן ניצח בו (בשניות), אם הוא מהיר מהזמן הכי טוב שלו בשלב הזה
        public static void SaveBestTime(int userId, int levelNumber, int seconds)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                //קודם יוצרים לשלב שורה עם הזמן הזה (אם עוד אין לו שורה), ואז מעדכנים אם הזמן החדש קצר יותר
                command.CommandText =
                    "INSERT OR IGNORE INTO UserLevel (UserId, LevelNumber, BestTime) VALUES (@id, @level, @seconds);" +
                    "UPDATE UserLevel SET BestTime = @seconds WHERE UserId = @id AND LevelNumber = @level AND BestTime > @seconds;";
                command.Parameters.AddWithValue("@id", userId);
                command.Parameters.AddWithValue("@level", levelNumber);
                command.Parameters.AddWithValue("@seconds", seconds);
                command.ExecuteNonQuery();
            }
        }

        //מחזירה את 5 השחקנים המובילים: קודם מי שעבר הכי הרבה שלבים, ובשוויון מי שהזמן הכולל שלו הכי קצר.
        //הזמן הכולל = סכום הזמנים הכי טובים שלו בכל השלבים שעבר
        public static List<HighScore> GetHighScores()
        {
            List<HighScore> highScores = new List<HighScore>();
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                //COUNT סופר כמה שלבים כל שחקן עבר, SUM מחבר את הזמנים שלו, ו-GROUP BY עושה שורה אחת לכל שחקן
                command.CommandText =
                    "SELECT UserName, COUNT(*) AS StagesCleared, SUM(BestTime) AS TotalSeconds " +
                    "FROM User JOIN UserLevel ON User.UserId = UserLevel.UserId " +
                    "GROUP BY User.UserId " +
                    "ORDER BY StagesCleared DESC, TotalSeconds ASC " +
                    "LIMIT 5";

                SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    HighScore highScore = new HighScore();
                    highScore.UserName = reader.GetString(0);
                    highScore.StagesCleared = reader.GetInt32(1);
                    highScore.TotalSeconds = reader.GetInt32(2);
                    highScores.Add(highScore);
                }
            }
            return highScores;
        }

        //מחזירה את 5 הזמנים הכי טובים בשלב אחד (levelNumber מ-1 עד 12), מהמהיר לאיטי
        public static List<HighScore> GetStageHighScores(int levelNumber)
        {
            List<HighScore> highScores = new List<HighScore>();
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    "SELECT UserName, BestTime " +
                    "FROM User JOIN UserLevel ON User.UserId = UserLevel.UserId " +
                    "WHERE LevelNumber = @level " +
                    "ORDER BY BestTime ASC " +
                    "LIMIT 5";
                command.Parameters.AddWithValue("@level", levelNumber);

                SqliteDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    HighScore highScore = new HighScore();
                    highScore.UserName = reader.GetString(0);
                    highScore.StagesCleared = 1;               //בטבלה של שלב אחד: השלב הזה
                    highScore.TotalSeconds = reader.GetInt32(1); //הזמן הכי טוב שלו בשלב
                    highScores.Add(highScore);
                }
            }
            return highScores;
        }
    }
}
