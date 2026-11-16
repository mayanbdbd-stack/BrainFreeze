using BrainFreeze.Classes;
using DBProject;
using DBProject.Models;
using GameEngine.GameServices;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class GamePage : Page
    {
        GameManager manager; //מנהל המשחק של השלב
        int stage;           //מספר השלב ברשימה Stages.Maps (מ-0 עד 11)

        public GamePage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            stage = (int)e.Parameter; //השלב שהשחקן בחר בדף בחירת השלב

            //הדף נרשם לאירועים של המנוע כדי להציג את הניקוד, הזמן, החיים וסוף השלב
            Manager.GameEvent.OnScoreRefresh += ShowScore;
            Manager.GameEvent.OnUpdateTime += ShowTime;
            Manager.GameEvent.OnRemoveLife += ShowLives;
            Manager.GameEvent.OnGameOver += ShowEndPanel;

            StartStage();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            //יוצאים מהדף: מבטלים את כל ההרשמות לאירועים, ועוצרים את הטיימרים ואת המקלדת.
            //קודם מבטלים, כדי שיציאה באמצע שלב לא תפעיל את ShowEndPanel ולא תשמור תוצאה של שלב שלא נגמר
            Manager.GameEvent.ResetAllActions();
            manager.GameOver();
        }

        //מתחילה את השלב הנוכחי מההתחלה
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

            manager.Start();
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
            SaveResult();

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

            //"הבא" מופיע רק אחרי ניצחון, ורק אם יש עוד שלב
            if (manager.Won && !lastStage)
                NextButton.Visibility = Visibility.Visible;
            else
                NextButton.Visibility = Visibility.Collapsed;

            EndPanel.Visibility = Visibility.Visible;
        }

        //שומרת במסד הנתונים את התוצאה של השלב שנגמר: מטבעות, השיא בשלב, והשלב הבא נפתח אחרי ניצחון
        private void SaveResult()
        {
            GameData gameData = GameManager.User.GameData;

            gameData.Money += manager.Score / 10; //מטבע על כל 10 נקודות

            //ניצחון בשלב האחרון שפתוח לשחקן פותח את השלב הבא (אם יש עוד שלב)
            if (manager.Won && stage + 1 == gameData.MaxLevel && gameData.MaxLevel < Stages.Maps.Length)
                gameData.MaxLevel++;

            DataBase.SaveGameData(gameData);
            DataBase.SaveBestScore(GameManager.User.UserId, stage + 1, manager.Score); //במסד הנתונים השלבים מ-1 עד 12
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
