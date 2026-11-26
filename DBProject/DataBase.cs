using DBProject.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;

namespace DBProject
{
    //כל הפעולות על מסד הנתונים של המשחק (SQLite). רק השרת משתמש במחלקה הזאת.
    //מסד הנתונים הוא הקובץ BrainFreeze.db בתיקייה של השרת, ויש בו 3 טבלאות:
    //User - המשתמשים, GameData - נתוני המשחק של כל משתמש, UserLevel - הזמן הכי טוב של כל משתמש בכל שלב שניצח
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

                    "CREATE TABLE IF NOT EXISTS GameData (" +
                    "UserId INTEGER PRIMARY KEY REFERENCES User(UserId), " +
                    "MaxLevel INTEGER NOT NULL, " +
                    "Money INTEGER NOT NULL);" +

                    "CREATE TABLE IF NOT EXISTS UserLevel (" +
                    "UserId INTEGER NOT NULL REFERENCES User(UserId), " +
                    "LevelNumber INTEGER NOT NULL, " +
                    "BestTime INTEGER NOT NULL, " +
                    "PRIMARY KEY (UserId, LevelNumber));";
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

        //מוסיפה משתמש חדש, ונתוני משחק עם ערכי ההתחלה: שלב 1 פתוח ו-0 מטבעות
        public static void AddUser(string userName, string password, string mail)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                //last_insert_rowid() הוא המספר ש-SQLite נתן עכשיו למשתמש החדש
                command.CommandText =
                    "INSERT INTO User (UserName, UserPassword, UserMail) VALUES (@name, @password, @mail);" +
                    "INSERT INTO GameData (UserId, MaxLevel, Money) VALUES (last_insert_rowid(), 1, 0);";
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
                    "SELECT User.UserId, UserName, UserPassword, UserMail, MaxLevel, Money " +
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
                return user;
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

        //שומרת את נתוני המשחק של השחקן (השלבים הפתוחים והמטבעות)
        public static void SaveGameData(GameData gameData)
        {
            using (SqliteConnection connection = Open())
            {
                SqliteCommand command = connection.CreateCommand();
                command.CommandText = "UPDATE GameData SET MaxLevel = @maxLevel, Money = @money WHERE UserId = @id";
                command.Parameters.AddWithValue("@maxLevel", gameData.MaxLevel);
                command.Parameters.AddWithValue("@money", gameData.Money);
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
    }
}
