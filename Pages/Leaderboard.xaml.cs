using BrainFreeze.Classes;
using DBProject.Models;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class Leaderboard : Page
    {
        int shownVersion = -1; //הגרסה האחרונה של הטבלה שהוצגה (כדי לא להציג טבלה ישנה)

        public Leaderboard()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב להודעות של השרת
            GameManager.Client.Send("GetLeaderboard", "");       //מבקשים את הטבלה
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        //השרת שולח טבלה חדשה בכל פעם שהניקוד משתנה
        private void MessageArrived(string command, string data)
        {
            if (command != "LeaderboardUpdated")
                return;

            LeaderboardUpdated update = JsonSerializer.Deserialize<LeaderboardUpdated>(data);
            if (update.Version < shownVersion)
                return; //טבלה ישנה, מתעלמים
            shownVersion = update.Version;

            //5 השורות של הטבלה: שם השחקן והניקוד שלו
            TextBlock[] names = { Name1, Name2, Name3, Name4, Name5 };
            TextBlock[] scores = { Score1, Score2, Score3, Score4, Score5 };

            //קודם מנקים את כל השורות, ואז ממלאים שורה לכל שחקן. אם יש פחות מ-5 שחקנים, שאר השורות נשארות "---"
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

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לתפריט
        }
    }
}
