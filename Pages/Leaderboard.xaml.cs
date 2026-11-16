using DBProject;
using DBProject.Models;
using System.Collections.Generic;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BrainFreeze.Pages
{
    public sealed partial class Leaderboard : Page
    {
        public Leaderboard()
        {
            this.InitializeComponent();

            //5 השורות של הטבלה: שם השחקן והניקוד שלו
            TextBlock[] names = { Name1, Name2, Name3, Name4, Name5 };
            TextBlock[] scores = { Score1, Score2, Score3, Score4, Score5 };

            //ממלאים שורה לכל שחקן מהמקום הראשון והלאה. אם יש פחות מ-5 שחקנים, שאר השורות נשארות "---"
            List<HighScore> highScores = DataBase.GetHighScores();
            for (int i = 0; i < highScores.Count; i++)
            {
                names[i].Text = highScores[i].UserName;
                scores[i].Text = highScores[i].TotalScore.ToString();
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לתפריט
        }
    }
}
