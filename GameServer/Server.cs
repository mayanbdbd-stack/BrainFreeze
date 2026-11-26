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
    //השרת של המשחק. הוא מחזיק את מסד הנתונים ואת החדר.
    //השרת לא מזיז דמויות: כל שחקן משחק את השלב אצלו, והשרת מתאם התחלה משותפת,
    //מקבל את הניקוד, שומר שיאים ושולח את טבלת השיאים לכולם.
    //כל הודעה היא פקודה (ב-Metadata["Command"]) ומידע (טקסט, בדרך כלל JSON של מחלקה מ-DBProject.Models)
    public class Server : WatsonTcpServer
    {
        const int StagesCount = 12;   //כמה שלבים יש במשחק
        const int SurviveStage = 8;   //שלב 3-2 הוא שלב "Survive": מנצחים בו רק אחרי 2 דקות שלמות
        const int StageSeconds = 120; //כמה שניות נמשך שלב
        const int MaxScore = 3000;    //ניקוד גבוה מזה בשלב אחד לא יכול להיות אמיתי

        List<Player> players = new List<Player>(); //כל הלקוחות המחוברים
        List<Player> room = new List<Player>();    //השחקנים בחדר, לפי סדר ההצטרפות. הראשון הוא המארח
        bool playing;           //האם סיבוב רץ עכשיו
        int roundId;            //מספר הסיבוב האחרון
        int roundStage;         //השלב של הסיבוב (מ-1 עד 12)
        DateTime roundStart;    //מתי הסיבוב מתחיל (שעון השרת)
        int leaderboardVersion; //הגרסה של טבלת השיאים
        object locker = new object(); //בעזרתו השרת מטפל בהודעה אחת בכל פעם, כדי ששני לקוחות לא ישנו את הרשימות באותו רגע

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
                if (player == null)
                    return;
                players.Remove(player);
                LeaveRoom(player); //אם הוא היה בחדר, כולם מקבלים את מצב החדר החדש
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
                        Send(player, "LeaderboardUpdated", LeaderboardJson());

                    //פקודות של שחקן מחובר בלבד: השרת יודע מי שלח לפי החיבור, ולכן אי אפשר לשנות ניקוד של מישהו אחר
                    else if (player.User == null)
                        return;
                    else if (command == "JoinRoom")
                        JoinRoom(player);
                    else if (command == "LeaveRoom")
                        LeaveRoom(player);
                    else if (command == "StartRound")
                        StartRound(player, data);
                    else if (command == "ScoreProgress")
                        UpdateScore(player, data);
                    else if (command == "StageFinished")
                        FinishStage(player, data);
                    else if (command == "LeaveRound")
                        LeaveRound(player);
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

        //מחברת את המשתמש לחיבור הזה, ושולחת לו את הנתונים שלו ואת טבלת השיאים
        private void LogIn(Player player, User user)
        {
            LeaveRoom(player);       //אם בחיבור הזה כבר היה משתמש אחר בחדר, הוא יוצא
            user.UserPassword = "";  //לא שולחים את הסיסמה חזרה ברשת
            player.User = user;
            Send(player, "LoginOk", JsonSerializer.Serialize(user));
            Send(player, "LeaderboardUpdated", LeaderboardJson());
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

        //השחקן נכנס לחדר (לדף בחירת השלב)
        private void JoinRoom(Player player)
        {
            if (!room.Contains(player))
                room.Add(player);
            SendRoom();
        }

        //השחקן יצא מהחדר (חזר לתפריט, התנתק או התחבר כמשתמש אחר)
        private void LeaveRoom(Player player)
        {
            if (!room.Contains(player))
                return;
            room.Remove(player);
            player.InRound = false;
            if (playing && !room.Any(p => p.InRound))
                playing = false; //אף אחד כבר לא משחק בסיבוב
            SendRoom();
        }

        //שולחת לכל מי שבחדר את מצב החדר: מי בחדר, מי המארח והאם סיבוב רץ
        private void SendRoom()
        {
            RoomState state = new RoomState();
            foreach (Player p in room)
                state.Players.Add(p.User.UserName);
            if (room.Count > 0)
                state.Host = room[0].User.UserName; //המארח הוא הראשון שנכנס לחדר
            state.Playing = playing;

            string json = JsonSerializer.Serialize(state);
            foreach (Player p in room)
                Send(p, "RoomUpdated", json);
        }

        //המארח בחר שלב: כל מי שבחדר מתחיל אותו באותו רגע, עוד 3 שניות לפי שעון השרת
        private void StartRound(Player player, string data)
        {
            int stage = int.Parse(data);
            if (room.Count == 0 || room[0] != player)
                return; //רק המארח מתחיל
            if (playing || stage < 1 || stage > StagesCount)
                return;

            playing = true;
            roundId++;
            roundStage = stage;
            roundStart = DateTime.UtcNow.AddSeconds(3); //ספירה לאחור 3, 2, 1
            foreach (Player p in room)
            {
                p.InRound = true;
                p.LastSequence = 0;
                p.LastScore = 0;
            }

            StartScheduled start = new StartScheduled();
            start.RoundId = roundId;
            start.StageNumber = stage;
            start.StartAtUtc = roundStart;
            start.ServerNowUtc = DateTime.UtcNow;
            string json = JsonSerializer.Serialize(start);
            foreach (Player p in room)
                Send(p, "StartScheduled", json);
            SendRoom(); //עכשיו Playing = true
            Console.WriteLine("Round " + roundId + ": stage " + stage + ", " + room.Count + " players");
        }

        //עדכון ניקוד באמצע שלב. השרת בודק שהוא שייך לסיבוב ולשלב הפעילים, שהוא חדש, ושהניקוד הגיוני
        private void UpdateScore(Player player, string data)
        {
            ScoreProgress progress = JsonSerializer.Deserialize<ScoreProgress>(data);
            if (!player.InRound || progress.RoundId != roundId || progress.StageNumber != roundStage)
                return; //לא מהסיבוב הזה
            if (progress.Sequence <= player.LastSequence)
                return; //עדכון ישן או כפול
            if (progress.Score < player.LastScore || progress.Score > MaxScore)
                return; //הניקוד במשחק רק עולה, ולא יכול להיות גבוה מדי

            player.LastSequence = progress.Sequence;
            player.LastScore = progress.Score;
            if (DataBase.SaveBestScore(player.User.UserId, progress.StageNumber, progress.Score))
                SendLeaderboardToAll(); //השיא השתנה, אז גם הסכום הכולל
        }

        //סוף שלב: נשלח פעם אחת. השרת שומר מטבעות, שיא, ופותח את השלב הבא אחרי ניצחון
        private void FinishStage(Player player, string data)
        {
            StageFinished result = JsonSerializer.Deserialize<StageFinished>(data);
            if (!player.InRound || result.RoundId != roundId || result.StageNumber != roundStage)
                return; //לא מהסיבוב הזה, או שהשלב כבר נשמר
            if (result.Score < player.LastScore || result.Score > MaxScore)
                return;
            double seconds = (DateTime.UtcNow - roundStart).TotalSeconds; //כמה זמן עבר לפי שעון השרת
            if (result.Won && roundStage == SurviveStage && seconds < StageSeconds - 5)
                return; //ניצחון בשלב Survive אפשרי רק כשהזמן נגמר

            GameData gameData = player.User.GameData;
            gameData.Money += result.Score / 10; //מטבע על כל 10 נקודות
            if (result.Won && result.StageNumber == gameData.MaxLevel && gameData.MaxLevel < StagesCount)
                gameData.MaxLevel++; //ניצחון בשלב האחרון שפתוח לשחקן פותח את הבא
            DataBase.SaveGameData(gameData);
            DataBase.SaveBestScore(player.User.UserId, result.StageNumber, result.Score);

            Send(player, "GameDataUpdated", JsonSerializer.Serialize(gameData));
            SendLeaderboardToAll();
            LeaveRound(player);
            Console.WriteLine(player.User.UserName + " finished stage " + result.StageNumber + ": " + result.Score + (result.Won ? " (won)" : " (lost)"));
        }

        //השחקן סיים את הסיבוב או יצא ממנו. כשאף אחד כבר לא משחק, הסיבוב נגמר והמארח יכול לבחור שלב חדש
        private void LeaveRound(Player player)
        {
            if (!player.InRound)
                return;
            player.InRound = false;
            if (!room.Any(p => p.InRound))
            {
                playing = false;
                SendRoom();
            }
        }

        //טבלת השיאים העדכנית כ-JSON
        private string LeaderboardJson()
        {
            LeaderboardUpdated leaderboard = new LeaderboardUpdated();
            leaderboard.Version = leaderboardVersion;
            leaderboard.Entries = DataBase.GetHighScores();
            return JsonSerializer.Serialize(leaderboard);
        }

        //שולחת את טבלת השיאים החדשה לכל הלקוחות המחוברים
        private void SendLeaderboardToAll()
        {
            leaderboardVersion++;
            string json = LeaderboardJson();
            foreach (Player p in players)
                Send(p, "LeaderboardUpdated", json);
        }
    }
}
