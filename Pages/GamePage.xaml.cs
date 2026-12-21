using BrainFreeze.Classes;
using DBProject.Models;
using DBProject;
using GameEngine.GameServices;
using System;
using Windows.Foundation;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class GamePage : Page
    {
        GameManager manager; //מנהל המשחק של השלב
        int stage;           //מספר השלב ברשימה Stages.Maps (מ-0 עד 11)
        Map customMap;       //מפה שנבנתה על ידי שחקן (null כשמשחקים באחד מ-12 השלבים)

        public GamePage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            if (e.Parameter is Map)
                customMap = (Map)e.Parameter; //מפה שהשחקן בחר בדף המפות
            else
                stage = (int)e.Parameter;     //השלב שהשחקן בחר בדף בחירת השלב

            //הדף נרשם לאירועים של המנוע כדי להציג את הניקוד, הזמן, החיים וסוף השלב
            Manager.GameEvent.OnScoreRefresh += ShowScore;
            Manager.GameEvent.OnUpdateTime += ShowTime;
            Manager.GameEvent.OnRemoveLife += ShowLives;
            Manager.GameEvent.OnGameOver += ShowEndPanel;

            if (GameManager.User != null) //אורח לא שולח לשרת כלום ולא מקבל ממנו תשובות
                GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובות של השרת

            StartStage();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            //יוצאים מהדף: מבטלים את כל ההרשמות לאירועים, ועוצרים את הטיימרים ואת המקלדת.
            //קודם מבטלים, כדי שיציאה באמצע שלב לא תפעיל את ShowEndPanel ולא תשלח תוצאה של שלב שלא נגמר
            Manager.GameEvent.ResetAllActions();
            manager.GameOver();
            if (GameManager.User != null)
                GameManager.Client.MessageArrived -= MessageArrived;
        }

        //מתחילה את השלב הנוכחי מההתחלה
        private void StartStage()
        {
            Board.Clear();

            //השחקן הקודם מפסיק להקשיב למקלדת (השחקן החדש יירשם כשהמפה נטענת)
            Manager.GameEvent.OnKeyDown = null;
            Manager.GameEvent.OnKeyUp = null;

            //הדמות והרקע שנבחרו בחנות (אם אין כאלה - ברירת המחדל)
            Board.Character = Products.Find(GameManager.CurrentData.CurrentCharacterId);
            if (Board.Character == null)
                Board.Character = Products.Find(Products.Vanilla);
            Board.BoardBackground = Products.Find(GameManager.CurrentData.CurrentBackgroundId);
            if (Board.BoardBackground == null)
                Board.BoardBackground = Products.Find(Products.Ice);
            ShowBackground();

            manager = new GameManager(Board);
            if (customMap != null)
            {
                Board.Goal = customMap.Goal;
                Board.RunawayGrapes = false;
                Board.LoadMap(customMap.MapText.Split('\n')); //המפה מגיעה כטקסט אחד, שורה בכל שורת טקסט
            }
            else
            {
                Board.Goal = Stages.Goals[stage];
                Board.RunawayGrapes = stage >= Stages.StagesPerWorld; //מעולם 2 והלאה הענבים בורחים מהשחקן
                Board.LoadMap(Stages.Maps[stage]);
            }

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
            if (customMap != null)
                StageText.Text = "Map \"" + customMap.MapName + "\" by " + customMap.Creator + ": " + goalText;
            else
                StageText.Text = "Stage " + (stage / Stages.StagesPerWorld + 1) + "-" + (stage % Stages.StagesPerWorld + 1) + ": " + goalText;
            ShowScore();
            ShowTime(manager.TimeLeft);
            ShowLives(manager.Lives);
            EndPanel.Visibility = Visibility.Collapsed;

            manager.Start();
            if (customMap == null && GameManager.User != null) //מפה של שחקן ומשחק של אורח לא נכנסים לטבלת השיאים
                GameManager.Client.Send("StageStarted", (stage + 1).ToString()); //השרת מתחיל למדוד את הזמן (בשרת השלבים מ-1 עד 12)
        }

        //מציגה את התמונה של הרקע שנבחר. ברקע Night החושך גדול מהלוח, אז חותכים אותו בגבולות הלוח
        private void ShowBackground()
        {
            ImageBrush brush = new ImageBrush();
            brush.ImageSource = new BitmapImage(new Uri("ms-appx:///Assets/" + Board.BoardBackground.Picture));
            Board.Background = brush;

            if (Board.BoardBackground.ProductId == Products.Night)
                Board.Clip = new RectangleGeometry { Rect = new Rect(0, 0, 720, 480) };
            else
                Board.Clip = null;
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
            if (customMap == null) //מפה של שחקן לא שולחת תוצאה לשרת
            {
                if (GameManager.User != null)
                    SendResult();
                else if (manager.Won && GameManager.CurrentData.MaxLevel < stage + 2)
                    GameManager.CurrentData.MaxLevel = stage + 2; //אורח ניצח: השלב הבא נפתח לו (רק עד שסוגרים את המשחק)
            }

            bool lastStage = stage == Stages.Maps.Length - 1;

            if (manager.Won && customMap != null)
                EndTitle.Text = "Map complete!";
            else if (manager.Won && lastStage)
                EndTitle.Text = "You finished the game!";
            else if (manager.Won)
                EndTitle.Text = "Stage complete!";
            else if (manager.TimeLeft == 0)
                EndTitle.Text = "Time's up!";
            else
                EndTitle.Text = "Game over";

            EndScore.Text = "Score: " + manager.Score;

            //"הבא" מופיע רק אחרי ניצחון, ורק אם יש עוד שלב
            if (manager.Won && !lastStage && customMap == null)
                NextButton.Visibility = Visibility.Visible;
            else
                NextButton.Visibility = Visibility.Collapsed;

            EndPanel.Visibility = Visibility.Visible;
        }

        //שולחת לשרת את התוצאה של השלב שנגמר. השרת שומר מטבעות, ואחרי ניצחון גם את הזמן ופותח את השלב הבא
        private void SendResult()
        {
            StageFinished result = new StageFinished();
            result.StageNumber = stage + 1; //בשרת השלבים מ-1 עד 12
            result.Won = manager.Won;
            result.Score = manager.Score;
            GameManager.Client.Send("StageFinished", JsonSerializer.Serialize(result));
        }

        //התשובה של השרת: נתוני המשחק החדשים (מטבעות ושלבים פתוחים)
        private void MessageArrived(string command, string data)
        {
            if (command == "GameDataUpdated")
                GameManager.User.GameData = JsonSerializer.Deserialize<GameData>(data);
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
            Frame.GoBack(); //חזרה לתפריט
        }
    }
}
