using BrainFreeze.Classes;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    //בחירת שלב: השחקן בוחר אחד מהשלבים שכבר פתוחים לו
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
            //אורח רואה תזכורת שההתקדמות שלו לא נשמרת
            if (GameManager.User == null)
                GuestText.Visibility = Visibility.Visible;
            else
                GuestText.Visibility = Visibility.Collapsed;

            //שלב פתוח אם השחקן כבר הגיע אליו (MaxLevel = כמה שלבים פתוחים לו), או כשכל השלבים פתוחים לבדיקות
            foreach (Button button in StageGrid.Children)
            {
                int stage = int.Parse(button.Tag.ToString()); //מספר השלב ברשימה Stages.Maps
                if (AllStagesOpen || stage < GameManager.CurrentData.MaxLevel)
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
            Frame.Navigate(typeof(GamePage), stage); //מעבר למשחק בשלב שנבחר
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לתפריט
        }
    }
}
