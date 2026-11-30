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
        int stage = 0; //איזו טבלה מוצגת: 0 = המשחק כולו, 1 עד 12 = שלב אחד

        public Leaderboard()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובה של השרת
            GameManager.Client.Send("GetLeaderboard", "0");      //בהתחלה: הטבלה של המשחק כולו
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        //לחיצה על "All stages" או על שלב: מבקשים מהשרת את הטבלה שלו
        private void BoardButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = (Button)sender;
            stage = int.Parse(button.Tag.ToString());

            if (stage == 0)
                TableTitle.Text = "All stages";
            else
                TableTitle.Text = "Stage " + ((stage - 1) / Stages.StagesPerWorld + 1) + "-" + ((stage - 1) % Stages.StagesPerWorld + 1); //למשל Stage 2-3

            GameManager.Client.Send("GetLeaderboard", stage.ToString());
        }

        //התשובה של השרת: 5 השחקנים המובילים בטבלה שביקשנו
        private void MessageArrived(string command, string data)
        {
            if (command != "Leaderboard")
                return;

            List<HighScore> highScores = JsonSerializer.Deserialize<List<HighScore>>(data);

            //5 השורות של הטבלה: שם השחקן, כמה שלבים עבר, והזמן שלו
            TextBlock[] names = { Name1, Name2, Name3, Name4, Name5 };
            TextBlock[] stages = { Stages1, Stages2, Stages3, Stages4, Stages5 };
            TextBlock[] times = { Time1, Time2, Time3, Time4, Time5 };

            //בטבלה של שלב אחד אין עמודת שלבים
            if (stage == 0)
                StagesHeader.Text = "Stages";
            else
                StagesHeader.Text = "";

            //קודם מנקים את כל השורות, ואז ממלאים שורה לכל שחקן. אם יש פחות מ-5 שחקנים, שאר השורות נשארות "---"
            for (int i = 0; i < 5; i++)
            {
                names[i].Text = "---";
                stages[i].Text = "";
                times[i].Text = "";
            }
            for (int i = 0; i < highScores.Count && i < 5; i++)
            {
                int seconds = highScores[i].TotalSeconds;
                names[i].Text = highScores[i].UserName;
                if (stage == 0)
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
