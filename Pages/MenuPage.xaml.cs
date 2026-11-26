using BrainFreeze.Classes;
using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class MenuPage : Page
    {
        bool connectionLost; //true אם חזרנו לתפריט כי החיבור לשרת נקטע

        public MenuPage()
        {
            this.InitializeComponent();
            Loaded += MenuPage_Loaded;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            connectionLost = e.Parameter as string == "lost";
        }

        //כשהתפריט מופיע ואין חיבור לשרת, נפתח חלון החיבור לשרת
        private async void MenuPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (GameManager.Client != null && GameManager.Client.Connected)
                return; //כבר מחוברים
            if (ConnectDialog.IsOpen)
                return; //החלון כבר פתוח

            ConnectDialog.IsOpen = true;
            await new ConnectDialog(connectionLost).ShowAsync();
            ConnectDialog.IsOpen = false;
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (GameManager.User == null)
                Frame.Navigate(typeof(Login));       //במשחק ברשת צריך להתחבר לפני שמשחקים
            else
                Frame.Navigate(typeof(StageSelect)); //מעבר לחדר ולבחירת השלב
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Login)); //מעבר לדף ההתחברות
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Register)); //מעבר לדף ההרשמה
        }

        private void ShopButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(ItemShop)); //מעבר לחנות
        }

        private void LeaderboardButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Leaderboard)); //מעבר לטבלת השיאים
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Settings)); //מעבר להגדרות
        }
    }
}
