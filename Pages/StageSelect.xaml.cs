using BrainFreeze.Classes;
using DBProject.Models;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    //החדר: כל השחקנים נמצאים כאן, והמארח בוחר שלב שכולם ישחקו
    public sealed partial class StageSelect : Page
    {
        //זמני, לבדיקות ולפיתוח: כל 12 השלבים פתוחים לכל שחקן.
        //לפני ההגשה משנים ל-false, ואז פתוחים רק השלבים שהשחקן כבר הגיע אליהם
        static readonly bool AllStagesOpen = true;

        public StageSelect()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב להודעות של השרת
            ShowStageButtons(false, false);                      //עד שהשרת עונה, כל הכפתורים חיוורים
            GameManager.Client.Send("JoinRoom", "");             //נכנסים לחדר
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;

            //מעבר למשחק משאיר אותנו בחדר, חזרה לתפריט מוציאה אותנו ממנו
            if (e.SourcePageType != typeof(GamePage))
                GameManager.Client.Send("LeaveRoom", "");
        }

        //ההודעות של השרת
        private void MessageArrived(string command, string data)
        {
            if (command == "RoomUpdated")
            {
                RoomState state = JsonSerializer.Deserialize<RoomState>(data);
                ShowRoom(state);
            }
            else if (command == "StartScheduled")
            {
                StartScheduled start = JsonSerializer.Deserialize<StartScheduled>(data);
                Frame.Navigate(typeof(GamePage), start); //מעבר למשחק
            }
        }

        //מציגה את השחקנים שבחדר, מה לעשות עכשיו, ואילו שלבים אפשר ללחוץ
        private void ShowRoom(RoomState state)
        {
            //למשל "In the room: Maayan (host), Dana"
            string players = "";
            for (int i = 0; i < state.Players.Count; i++)
            {
                if (i > 0)
                    players += ", ";
                players += state.Players[i];
                if (state.Players[i] == state.Host)
                    players += " (host)";
            }
            PlayersText.Text = "In the room: " + players;

            bool isHost = state.Host == GameManager.User.UserName;

            if (state.Playing)
                StatusText.Text = "A round is being played. Wait for it to end...";
            else if (isHost)
                StatusText.Text = "Choose a stage. Everyone in the room will play it.";
            else
                StatusText.Text = "Waiting for " + state.Host + " to choose a stage...";

            ShowStageButtons(isHost, state.Playing);
        }

        //שלב פתוח רק למארח, כשאין סיבוב, ורק אם הוא פתוח לו (MaxLevel = כמה שלבים פתוחים לו), או כשכל השלבים פתוחים לבדיקות
        private void ShowStageButtons(bool isHost, bool playing)
        {
            foreach (Button button in StageGrid.Children)
            {
                int stage = int.Parse(button.Tag.ToString()); //מספר השלב ברשימה Stages.Maps
                if (isHost && !playing && (AllStagesOpen || stage < GameManager.User.GameData.MaxLevel))
                {
                    button.IsEnabled = true;
                    button.Opacity = 1;
                }
                else
                {
                    button.IsEnabled = false;
                    button.Opacity = 0.4; //שלב נעול נראה חיוור
                }
            }
        }

        private void StageButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = (Button)sender;
            int stage = int.Parse(button.Tag.ToString());
            GameManager.Client.Send("StartRound", (stage + 1).ToString()); //השרת מתחיל סיבוב לכולם (בשרת השלבים מ-1 עד 12)
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לתפריט
        }
    }
}
