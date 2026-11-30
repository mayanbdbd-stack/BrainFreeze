using DBProject;
using DBProject.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using WatsonTcp;

namespace GameServer
{
    //השרת של המשחק: מחזיק את מסד הנתונים.
    //כל שחקן משחק את השלבים אצלו, והשרת מטפל במשתמשים, שומר את ההתקדמות, המטבעות והזמנים,
    //ושולח את טבלת השיאים.
    //כל הודעה היא פקודה (ב-Metadata["Command"]) ומידע (טקסט, בדרך כלל JSON של מחלקה מ-DBProject.Models)
    public class Server : WatsonTcpServer
    {
        const int StagesCount = 12;   //כמה שלבים יש במשחק
        const int SurviveStage = 8;   //שלב 3-2 הוא שלב "Survive": מנצחים בו רק אחרי 2 דקות שלמות
        const int StageSeconds = 120; //כמה שניות נמשך שלב לכל היותר
        const int MaxScore = 3000;    //ניקוד גבוה מזה בשלב אחד לא יכול להיות אמיתי

        List<Player> players = new List<Player>(); //כל הלקוחות המחוברים
        object locker = new object(); //בעזרתו השרת מטפל בהודעה אחת בכל פעם, כדי ששני לקוחות לא ישנו את הרשימה באותו רגע

        public Server(string ip, int port) : base(ip, port)
        {
            Events.ClientConnected += ClientConnected;
            Events.ClientDisconnected += ClientDisconnected;
            Events.MessageReceived += MessageReceived;

            DataBase.CreateTables(); //יוצרים את הטבלאות, אם עוד אין
            Start();
        }

        private void ClientConnected(object sender, ConnectionEventArgs e)
        {
            lock (locker)
            {
                Player player = new Player();
                player.Guid = e.Client.Guid;
                player.IpPort = e.Client.IpPort;
                players.Add(player);
                Console.WriteLine(e.Client.IpPort + " connected");
            }
        }

        private void ClientDisconnected(object sender, DisconnectionEventArgs e)
        {
            lock (locker)
            {
                Player player = players.FirstOrDefault(p => p.Guid == e.Client.Guid); //מוצאים את השחקן שהתנתק
                players.Remove(player);
                Console.WriteLine(e.Client.IpPort + " disconnected");
            }
        }

        private void MessageReceived(object sender, MessageReceivedEventArgs e)
        {
            if (e.Metadata == null || !e.Metadata.ContainsKey("Command"))
                return; //הודעה בלי פקודה

            string command = e.Metadata["Command"].ToString(); //הפקודה נשלחה ב-Metadata
            string data = Encoding.UTF8.GetString(e.Data);      //המידע עצמו, מבתים לטקסט

            lock (locker)
            {
                Player player = players.FirstOrDefault(p => p.Guid == e.Client.Guid);
                if (player == null)
                    return;

                try
                {
                    //פקודות שמותר לשלוח גם בלי להתחבר
                    if (command == "Register")
                        Register(player, data);
                    else if (command == "Login" || command == "ResumeSession")
                        Login(player, data); //חיבור מחדש אחרי ניתוק = התחברות עם השם והסיסמה ששמורים במשחק
                    else if (command == "ResetPassword")
                        ResetPassword(player, data);
                    else if (command == "GetLeaderboard")
                        SendLeaderboard(player, data);

                    //פקודות של שחקן מחובר בלבד: השרת יודע מי שלח לפי החיבור, ולכן אי אפשר לשנות נתונים של מישהו אחר
                    else if (player.User == null)
                        return;
                    else if (command == "StageStarted")
                        StartStage(player, data);
                    else if (command == "StageFinished")
                        FinishStage(player, data);
                    else if (command == "Logout")
                        Logout(player);
                    else if (command == "GetMaps")
                        Send(player, "Maps", JsonSerializer.Serialize(DataBase.GetMaps()));
                    else if (command == "SaveMap")
                        SaveMap(player, data);
                    else if (command == "DeleteMap")
                        DeleteMap(player, data);
                    else if (command == "GetShop")
                        SendShop(player);
                    else if (command == "BuyProduct")
                        BuyProduct(player, data);
                    else if (command == "SelectProduct")
                        SelectProduct(player, data);
                }
                catch (Exception ex)
                {
                    //הודעה שבורה לא מפילה את השרת
                    Console.WriteLine("Bad message " + command + " from " + player.IpPort + ": " + ex.Message);
                }
            }
        }

        //שולחת ללקוח אחד פקודה ומידע. הפקודה נשלחת ב-Metadata
        private void Send(Player player, string command, string data)
        {
            Dictionary<string, object> metadata = new Dictionary<string, object>();
            metadata.Add("Command", command);
            SendAsync(player.Guid, data, metadata).Wait();
        }

        //הרשמה: השרת בודק שוב את כל הכללים, כי אסור לסמוך על מה שהלקוח בדק
        private void Register(Player player, string data)
        {
            User user = JsonSerializer.Deserialize<User>(data);

            string error = "";
            if (user.UserName == null || user.UserName.Length < 3 || user.UserName.Length > 12)
                error = "The username must be 3 to 12 characters.";
            else if (!User.IsValidMail(user.UserMail))
                error = "Please enter a real email, like name@mail.com.";
            else if (user.UserPassword == null || user.UserPassword.Length < 4)
                error = "The password must be at least 4 characters.";
            else if (DataBase.UserExists(user.UserName))
                error = "This username is taken. Please choose another one.";

            if (error != "")
            {
                Send(player, "RegisterFailed", error);
                return;
            }

            DataBase.AddUser(user.UserName, user.UserPassword, user.UserMail);
            LogIn(player, DataBase.Login(user.UserName, user.UserPassword)); //המשתמש החדש מחובר מיד
        }

        //התחברות עם שם וסיסמה
        private void Login(Player player, string data)
        {
            User typed = JsonSerializer.Deserialize<User>(data); //מה שהשחקן הקליד
            User user = null;
            if (typed.UserName != null && typed.UserPassword != null)
                user = DataBase.Login(typed.UserName, typed.UserPassword);

            if (user == null)
                Send(player, "LoginFailed", "Wrong username or password.");
            else if (players.Any(p => p != player && p.User != null && p.User.UserId == user.UserId))
                Send(player, "LoginFailed", "This user is already playing on another computer.");
            else
                LogIn(player, user);
        }

        //מחברת את המשתמש לחיבור הזה ושולחת לו את הנתונים שלו
        private void LogIn(Player player, User user)
        {
            user.UserPassword = ""; //לא שולחים את הסיסמה חזרה ברשת
            player.User = user;
            player.Stage = 0;
            Send(player, "LoginOk", JsonSerializer.Serialize(user));
            Console.WriteLine(user.UserName + " logged in from " + player.IpPort);
        }

        //התנתקות: החיבור נשאר, אבל אין בו יותר משתמש (כך אפשר להתחבר עם המשתמש הזה גם ממחשב אחר)
        private void Logout(Player player)
        {
            Console.WriteLine(player.User.UserName + " logged out");
            player.User = null;
            player.Stage = 0;
        }

        //שולחת לשחקן את מצב החנות שלו: מה הוא קנה, המטבעות, והדמות והרקע שבחר
        private void SendShop(Player player)
        {
            ShopState shop = new ShopState();
            shop.Owned = DataBase.GetOwnedProducts(player.User.UserId);
            shop.GameData = player.User.GameData;
            Send(player, "Shop", JsonSerializer.Serialize(shop));
        }

        //קנייה בחנות: השרת בודק את המטבעות בעצמו, כדי שאי אפשר יהיה לקנות בלי מספיק מטבעות
        private void BuyProduct(Player player, string data)
        {
            Product product = Products.Find(int.Parse(data));
            GameData gameData = player.User.GameData;

            if (product == null || product.ProductPrice == 0)
                Send(player, "BuyFailed", "This item can't be bought.");
            else if (DataBase.GetOwnedProducts(player.User.UserId).Contains(product.ProductId))
                Send(player, "BuyFailed", "You already have " + product.ProductName + ".");
            else if (gameData.Money < product.ProductPrice)
                Send(player, "BuyFailed", "Not enough coins for " + product.ProductName + ".");
            else
            {
                gameData.Money -= product.ProductPrice;
                DataBase.AddUserProduct(player.User.UserId, product.ProductId);
                UseProduct(gameData, product); //מה שקונים מתחילים להשתמש בו מיד
                DataBase.SaveGameData(gameData);
                SendShop(player);
                Console.WriteLine(player.User.UserName + " bought " + product.ProductName);
            }
        }

        //בחירה בחנות: אפשר לבחור רק מוצר שהשחקן קנה, או מוצר חינמי
        private void SelectProduct(Player player, string data)
        {
            Product product = Products.Find(int.Parse(data));
            if (product == null)
                return;
            if (product.ProductPrice > 0 && !DataBase.GetOwnedProducts(player.User.UserId).Contains(product.ProductId))
            {
                Send(player, "BuyFailed", "Buy " + product.ProductName + " first.");
                return;
            }
            UseProduct(player.User.GameData, product);
            DataBase.SaveGameData(player.User.GameData);
            SendShop(player);
        }

        //רקע מחליף את הרקע שנבחר, וטעם או תמונה של חבר מחליפים את הדמות
        private void UseProduct(GameData gameData, Product product)
        {
            if (product.Kind == "Background")
                gameData.CurrentBackgroundId = product.ProductId;
            else
                gameData.CurrentCharacterId = product.ProductId;
        }

        //שמירת מפה מבונה השלבים: השרת בודק אותה שוב, ומפה קיימת רק מי שבנה אותה יכול לשנות
        private void SaveMap(Player player, string data)
        {
            Map map = JsonSerializer.Deserialize<Map>(data);

            string error = MapChecker.Check(map);
            if (error != "")
            {
                Send(player, "MapFailed", error);
                return;
            }
            if (map.MapId != 0 && DataBase.GetMapOwner(map.MapId) != player.User.UserId)
            {
                Send(player, "MapFailed", "You can only change your own maps.");
                return;
            }

            map.UserId = player.User.UserId; //הבונה הוא תמיד מי שמחובר בחיבור הזה, לא מה שהלקוח כתב
            DataBase.SaveMap(map);
            Send(player, "MapSaved", "ok");
            Console.WriteLine(player.User.UserName + " saved the map " + map.MapName);
        }

        //מחיקת מפה: רק מי שבנה אותה. אחרי המחיקה השרת שולח את רשימת המפות החדשה
        private void DeleteMap(Player player, string data)
        {
            int mapId = int.Parse(data);
            if (DataBase.GetMapOwner(mapId) != player.User.UserId)
            {
                Send(player, "MapFailed", "You can only delete your own maps.");
                return;
            }
            DataBase.DeleteMap(mapId);
            Send(player, "Maps", JsonSerializer.Serialize(DataBase.GetMaps()));
            Console.WriteLine(player.User.UserName + " deleted map " + mapId);
        }

        //טבלת השיאים. המידע הוא מספר: "0" = המשחק כולו, "1" עד "12" = שלב אחד
        private void SendLeaderboard(Player player, string data)
        {
            int stage = int.Parse(data);
            List<HighScore> highScores;
            if (stage >= 1 && stage <= StagesCount)
                highScores = DataBase.GetStageHighScores(stage); //5 הזמנים הכי טובים בשלב
            else
                highScores = DataBase.GetHighScores();           //לפי מספר השלבים ואז הזמן הכולל
            Send(player, "Leaderboard", JsonSerializer.Serialize(highScores));
        }

        //שכחתי סיסמה: הסיסמה מתחלפת רק אם שם המשתמש והאימייל מתאימים, והסיסמה החדשה שונה מהקודמת
        private void ResetPassword(Player player, string data)
        {
            User typed = JsonSerializer.Deserialize<User>(data); //UserPassword = הסיסמה החדשה

            string oldPassword = null;
            if (typed.UserName != null && typed.UserMail != null)
                oldPassword = DataBase.GetPassword(typed.UserName, typed.UserMail); //null אם השם והאימייל לא מתאימים

            if (typed.UserPassword == null || typed.UserPassword.Length < 4)
                Send(player, "ResetFailed", "The password must be at least 4 characters.");
            else if (oldPassword == null)
                Send(player, "ResetFailed", "This username and email don't match.");
            else if (typed.UserPassword == oldPassword)
                Send(player, "ResetFailed", "The new password must be different from the old one.");
            else
            {
                DataBase.ResetPassword(typed.UserName, typed.UserMail, typed.UserPassword);
                Send(player, "ResetOk", "ok");
            }
        }

        //השחקן התחיל שלב: השרת זוכר איזה שלב ומתי, כדי למדוד את הזמן בעצמו
        private void StartStage(Player player, string data)
        {
            int stage = int.Parse(data);
            if (stage < 1 || stage > player.User.GameData.MaxLevel)
            {
                player.Stage = 0; //שלב שעוד לא נפתח לשחקן לא נשמר
                return;
            }
            player.Stage = stage;
            player.StageStart = DateTime.UtcNow;
        }

        //סוף שלב: השרת שומר מטבעות, ואחרי ניצחון גם את הזמן הכי טוב ופותח את השלב הבא
        private void FinishStage(Player player, string data)
        {
            StageFinished result = JsonSerializer.Deserialize<StageFinished>(data);
            if (player.Stage == 0 || result.StageNumber != player.Stage)
                return; //זה לא השלב שהשחקן התחיל, או שהתוצאה שלו כבר נשמרה
            if (result.Score < 0 || result.Score > MaxScore)
                return; //ניקוד לא אפשרי
            player.Stage = 0; //תוצאה אחת לכל התחלה של שלב

            //הרקע שהשחקן בחר משנה את החוקים, והשרת יודע אותו ממסד הנתונים (לא מההודעה)
            GameData gameData = player.User.GameData;
            int stageSeconds = StageSeconds;
            if (gameData.CurrentBackgroundId == Products.Candy)
                stageSeconds = 60; //ברקע Candy שלב נמשך דקה אחת

            //השרת מודד את הזמן בעצמו: מההודעה StageStarted עד עכשיו
            int seconds = (int)Math.Round((DateTime.UtcNow - player.StageStart).TotalSeconds);
            if (seconds < 1)
                seconds = 1;
            if (seconds > stageSeconds)
                seconds = stageSeconds; //שלב לא נמשך יותר מהזמן שלו (עיכוב ברשת לא נחשב)

            bool won = result.Won;
            if (won && result.StageNumber == SurviveStage && seconds < stageSeconds - 5)
                won = false; //ניצחון בשלב Survive אפשרי רק כשהזמן נגמר

            int coins = result.Score / 10; //מטבע על כל 10 נקודות, גם אחרי הפסד
            if (gameData.CurrentBackgroundId == Products.Night)
                coins = coins * 2;         //ברקע Night המטבעות כפולים
            gameData.Money += coins;
            if (won)
            {
                DataBase.SaveBestTime(player.User.UserId, result.StageNumber, seconds);
                if (result.StageNumber == gameData.MaxLevel && gameData.MaxLevel < StagesCount)
                    gameData.MaxLevel++; //ניצחון בשלב האחרון שפתוח לשחקן פותח את הבא
            }
            DataBase.SaveGameData(gameData);

            Send(player, "GameDataUpdated", JsonSerializer.Serialize(gameData));
            Console.WriteLine(player.User.UserName + " finished stage " + result.StageNumber + " in " + seconds + " s" + (won ? " (won)" : " (lost)"));
        }
    }
}
