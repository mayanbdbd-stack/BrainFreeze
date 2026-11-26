using BrainFreeze.Classes;
using DBProject.Models;
using System.Collections.Generic;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class Leaderboard : Page
    {
        public Leaderboard()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובה של השרת
            GameManager.Client.Send("GetLeaderboard", "");       //מבקשים את הטבלה מהשרת
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        //התשובה של השרת: 5 השחקנים המובילים
        private void MessageArrived(string command, string data)
        {
            if (command != "Leaderboard")
                return;

            List<HighScore> highScores = JsonSerializer.Deserialize<List<HighScore>>(data);

            //5 השורות של הטבלה: שם השחקן, כמה שלבים עבר, והזמן הכולל שלו
            TextBlock[] names = { Name1, Name2, Name3, Name4, Name5 };
            TextBlock[] stages = { Stages1, Stages2, Stages3, Stages4, Stages5 };
            TextBlock[] times = { Time1, Time2, Time3, Time4, Time5 };

            //ממלאים שורה לכל שחקן מהמקום הראשון והלאה. אם יש פחות מ-5 שחקנים, שאר השורות נשארות "---"
            for (int i = 0; i < highScores.Count && i < 5; i++)
            {
                int seconds = highScores[i].TotalSeconds;
                names[i].Text = highScores[i].UserName;
                stages[i].Text = highScores[i].StagesCleared.ToString();
                times[i].Text = seconds / 60 + ":" + (seconds % 60).ToString("00"); //למשל 12:05
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לתפריט
        }
    }
}
