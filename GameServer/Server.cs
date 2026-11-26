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
                        Send(player, "Leaderboard", JsonSerializer.Serialize(DataBase.GetHighScores()));

                    //פקודות של שחקן מחובר בלבד: השרת יודע מי שלח לפי החיבור, ולכן אי אפשר לשנות נתונים של מישהו אחר
                    else if (player.User == null)
                        return;
                    else if (command == "StageStarted")
                        StartStage(player, data);
                    else if (command == "StageFinished")
                        FinishStage(player, data);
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
            else if (user.UserMail == null || !user.UserMail.Contains("@"))
                error = "Please enter a real email.";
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

        //שכחתי סיסמה: הסיסמה מתחלפת רק אם שם המשתמש והאימייל מתאימים
        private void ResetPassword(Player player, string data)
        {
            User typed = JsonSerializer.Deserialize<User>(data); //UserPassword = הסיסמה החדשה

            if (typed.UserPassword == null || typed.UserPassword.Length < 4)
                Send(player, "ResetFailed", "The password must be at least 4 characters.");
            else if (typed.UserName == null || typed.UserMail == null || !DataBase.ResetPassword(typed.UserName, typed.UserMail, typed.UserPassword))
                Send(player, "ResetFailed", "This username and email don't match.");
            else
                Send(player, "ResetOk", "ok");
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

            //השרת מודד את הזמן בעצמו: מההודעה StageStarted עד עכשיו
            int seconds = (int)Math.Round((DateTime.UtcNow - player.StageStart).TotalSeconds);
            if (seconds < 1)
                seconds = 1;
            if (seconds > StageSeconds)
                seconds = StageSeconds; //שלב נגמר תמיד אחרי 2 דקות לכל היותר (עיכוב ברשת לא נחשב)

            bool won = result.Won;
            if (won && result.StageNumber == SurviveStage && seconds < StageSeconds - 5)
                won = false; //ניצחון בשלב Survive אפשרי רק כשהזמן נגמר

            GameData gameData = player.User.GameData;
            gameData.Money += result.Score / 10; //מטבע על כל 10 נקודות, גם אחרי הפסד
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
