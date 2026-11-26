using BrainFreeze.Classes;
using DBProject.Models;
using GameEngine.GameServices;
using System;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class GamePage : Page
    {
        GameManager manager; //מנהל המשחק של השלב
        int stage;           //מספר השלב ברשימה Stages.Maps (מ-0 עד 11)
        int roundId;         //מספר הסיבוב, כפי שהשרת קבע
        int sequence;        //מספר ההודעה הנוכחית של ScoreProgress (מתחיל מ-1 בכל סיבוב)
        int shownVersion = -1; //הגרסה האחרונה של הטבלה החיה שהוצגה

        DispatcherTimer countdownTimer; //הטיימר של הספירה לאחור
        DateTime startTime;             //הזמן במחשב הזה שבו הסיבוב מתחיל

        public GamePage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            //הדף נרשם לאירועים של המנוע כדי להציג את הניקוד, הזמן, החיים וסוף השלב
            Manager.GameEvent.OnScoreRefresh += ShowScore;
            Manager.GameEvent.OnScoreRefresh += SendProgress;
            Manager.GameEvent.OnUpdateTime += ShowTime;
            Manager.GameEvent.OnRemoveLife += ShowLives;
            Manager.GameEvent.OnGameOver += ShowEndPanel;

            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב להודעות של השרת
            GameManager.Client.Send("GetLeaderboard", "");       //מבקשים את הטבלה החיה

            countdownTimer = new DispatcherTimer();
            countdownTimer.Interval = TimeSpan.FromMilliseconds(100);
            countdownTimer.Tick += Countdown_Tick;

            BeginRound((StartScheduled)e.Parameter); //ההודעה מהשרת שהסיבוב מתחיל
        }

        //מכינה סיבוב: בונה את השלב ומתחילה ספירה לאחור עד הזמן שהשרת קבע
        private void BeginRound(StartScheduled start)
        {
            stage = start.StageNumber - 1; //בשרת השלבים מ-1 עד 12, ובמשחק מ-0 עד 11
            roundId = start.RoundId;
            sequence = 1;

            StartStage();

            //הסיבוב מתחיל בזמן שהשרת קבע: הזמן שנשאר עד ההתחלה מתווסף לשעה במחשב הזה
            startTime = DateTime.Now + (start.StartAtUtc - start.ServerNowUtc);
            CountdownText.Visibility = Visibility.Visible;
            countdownTimer.Start();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            //יוצאים מהדף: מבטלים את כל ההרשמות לאירועים, ועוצרים את הטיימרים ואת המקלדת.
            //קודם מבטלים, כדי שיציאה באמצע שלב לא תפעיל את ShowEndPanel ולא תשלח תוצאה של שלב שלא נגמר
            Manager.GameEvent.ResetAllActions();
            manager.GameOver();

            countdownTimer.Stop(); //אם הספירה לאחור עוד רצה
            GameManager.Client.Send("LeaveRound", "");
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        //כל 100 מילי-שניות: מציגה את הספירה לאחור, וכשהזמן מגיע מתחילה את הסיבוב
        private void Countdown_Tick(object sender, object e)
        {
            double secondsLeft = (startTime - DateTime.Now).TotalSeconds;

            if (secondsLeft > 0)
            {
                CountdownText.Text = Math.Ceiling(secondsLeft).ToString(); //3, 2, 1
            }
            else
            {
                countdownTimer.Stop();
                CountdownText.Visibility = Visibility.Collapsed;
                manager.Start(); //עכשיו השחקן והמפלצות מתחילים לזוז
            }
        }

        //ההודעות של השרת
        private void MessageArrived(string command, string data)
        {
            if (command == "LeaderboardUpdated")
            {
                LeaderboardUpdated update = JsonSerializer.Deserialize<LeaderboardUpdated>(data);
                ShowLiveTop5(update);
            }
            else if (command == "GameDataUpdated")
            {
                GameManager.User.GameData = JsonSerializer.Deserialize<GameData>(data); //המטבעות והשלב הפתוח אחרי הסיבוב
            }
            else if (command == "StartScheduled")
            {
                //המארח התחיל סיבוב חדש בזמן שהשחקן עוד ראה את סוף הסיבוב הקודם: מתחילים אותו כאן
                BeginRound(JsonSerializer.Deserialize<StartScheduled>(data));
            }
        }

        //מציגה את 5 המובילים בטבלה החיה
        private void ShowLiveTop5(LeaderboardUpdated update)
        {
            if (update.Version < shownVersion)
                return; //טבלה ישנה, מתעלמים
            shownVersion = update.Version;

            TextBlock[] names = { LiveName1, LiveName2, LiveName3, LiveName4, LiveName5 };
            TextBlock[] scores = { LiveScore1, LiveScore2, LiveScore3, LiveScore4, LiveScore5 };

            //קודם מנקים את כל השורות, ואז ממלאים שורה לכל שחקן
            for (int i = 0; i < 5; i++)
            {
                names[i].Text = "---";
                scores[i].Text = "0";
            }
            for (int i = 0; i < update.Entries.Count && i < 5; i++)
            {
                names[i].Text = update.Entries[i].UserName;
                scores[i].Text = update.Entries[i].TotalScore.ToString();
            }
        }

        //שולחת לשרת את מצב השחקן (המנוע מפעיל אותה דרך האירוע OnScoreRefresh)
        private void SendProgress()
        {
            ScoreProgress progress = new ScoreProgress();
            progress.RoundId = roundId;
            progress.StageNumber = stage + 1;
            progress.Sequence = sequence;
            progress.Score = manager.Score;
            progress.Lives = manager.Lives;
            progress.ElapsedSeconds = 120 - manager.TimeLeft;
            sequence++;
            GameManager.Client.Send("ScoreProgress", JsonSerializer.Serialize(progress));
        }

        //בונה את השלב הנוכחי מההתחלה (המשחק מתחיל רק כשהספירה לאחור נגמרת)
        private void StartStage()
        {
            Board.Clear();

            //השחקן הקודם מפסיק להקשיב למקלדת (השחקן החדש יירשם כשהמפה נטענת)
            Manager.GameEvent.OnKeyDown = null;
            Manager.GameEvent.OnKeyUp = null;

            manager = new GameManager(Board);
            Board.Goal = Stages.Goals[stage];
            Board.RunawayGrapes = stage >= Stages.StagesPerWorld; //מעולם 2 והלאה הענבים בורחים מהשחקן
            Board.LoadMap(Stages.Maps[stage]);

            //שם השלב והמטרה שלו, למשל "Stage 1-3: Freeze all the monsters at once!"
            string goalText = "Collect all the fruit!";
            if (Board.Goal == "DeepFreeze")
                goalText = "Freeze all the monsters at once!";
            if (Board.Goal == "Escape")
                goalText = "Collect all the fruit, then run to the exit!";
            if (Board.Goal == "Survive")
                goalText = "Stay alive until the time runs out!";
            if (Board.Goal == "Protect")
                goalText = "Collect all the fruit and keep the cone safe!";
            if (Board.Goal == "Yeti")
                goalText = "Freeze the Yeti 3 times!";
            StageText.Text = "Stage " + (stage / Stages.StagesPerWorld + 1) + "-" + (stage % Stages.StagesPerWorld + 1) + ": " + goalText;
            ShowScore();
            ShowTime(manager.TimeLeft);
            ShowLives(manager.Lives);
            EndPanel.Visibility = Visibility.Collapsed;
        }

        //מציגה את הניקוד (המנוע מפעיל אותה דרך האירוע OnScoreRefresh)
        private void ShowScore()
        {
            ScoreText.Text = "Score: " + manager.Score;
        }

        //מציגה כמה חיים נשארו (המנוע מפעיל אותה דרך האירוע OnRemoveLife)
        private void ShowLives(int lives)
        {
            LivesText.Text = "Lives: " + lives;
        }

        //מציגה את הזמן שנשאר בדקות ושניות, למשל 1:05 (המנוע מפעיל אותה דרך האירוע OnUpdateTime)
        private void ShowTime(int seconds)
        {
            TimeText.Text = "Time: " + seconds / 60 + ":" + (seconds % 60).ToString("00");
        }

        //סוף השלב: מציגה אם ניצחת או הפסדת (המנוע מפעיל אותה דרך האירוע OnGameOver)
        private void ShowEndPanel()
        {
            //שולחים לשרת את תוצאת הסיבוב, והוא שומר אותה במסד הנתונים
            StageFinished finished = new StageFinished();
            finished.RoundId = roundId;
            finished.StageNumber = stage + 1;
            finished.Won = manager.Won;
            finished.Score = manager.Score;
            finished.ElapsedSeconds = 120 - manager.TimeLeft;
            GameManager.Client.Send("StageFinished", JsonSerializer.Serialize(finished));

            bool lastStage = stage == Stages.Maps.Length - 1;

            if (manager.Won && lastStage)
                EndTitle.Text = "You finished the game!";
            else if (manager.Won)
                EndTitle.Text = "Stage complete!";
            else if (manager.TimeLeft == 0)
                EndTitle.Text = "Time's up!";
            else
                EndTitle.Text = "Game over";

            EndScore.Text = "Score: " + manager.Score;

            //בסיבוב אונליין הסיבוב הבא מתחיל מהחדר, אז "נסה שוב" ו"הבא" תמיד מוסתרים
            RetryButton.Visibility = Visibility.Collapsed;
            NextButton.Visibility = Visibility.Collapsed;

            EndPanel.Visibility = Visibility.Visible;
        }

        private void RetryButton_Click(object sender, RoutedEventArgs e)
        {
            StartStage(); //אותו שלב מההתחלה
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            stage++;      //השלב הבא
            StartStage();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לחדר
        }
    }
}
