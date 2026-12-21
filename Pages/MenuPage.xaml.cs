using BrainFreeze.Classes;
using System;
using System.Threading.Tasks;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class MenuPage : Page
    {
        static bool playOffline; //true אם השחקן בחר "Play as guest" בחלון החיבור, ואז החלון לא נפתח שוב לבד
        bool connectionLost;     //true אם חזרנו לתפריט כי החיבור לשרת נקטע

        public MenuPage()
        {
            this.InitializeComponent();
            Loaded += MenuPage_Loaded;
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            //בחזרה אחורה (Back) לתפריט הפרמטר הישן נשאר, לכן בודקים שזה מעבר חדש
            connectionLost = e.Parameter as string == "lost" && e.NavigationMode == NavigationMode.New;
            ShowUser();
        }

        //כשהתפריט מופיע ואין חיבור לשרת, נפתח חלון החיבור לשרת
        private async void MenuPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (playOffline && !connectionLost)
                return; //השחקן כבר בחר לשחק בלי שרת

            await Connect();
        }

        //מתחברת לשרת אם עוד אין חיבור, ומחזירה אם יש עכשיו חיבור
        private async Task<bool> Connect()
        {
            if (GameManager.Client != null && GameManager.Client.Connected)
                return true;  //כבר מחוברים
            if (ConnectDialog.IsOpen)
                return false; //החלון כבר פתוח

            ConnectDialog.IsOpen = true;
            ContentDialogResult result = await new ConnectDialog(connectionLost).ShowAsync();
            ConnectDialog.IsOpen = false;

            bool connected = result == ContentDialogResult.Primary; //Primary = הכפתור Connect, והחיבור הצליח
            if (!connected)
            {
                playOffline = true;
                GameManager.User = null; //בלי שרת משחקים רק כאורח
            }
            ShowUser();
            return connected;
        }

        //פותחת דף שצריך את השרת (התחברות, הרשמה, טבלת השיאים): קודם מתחברים, ואז עוברים לדף
        private async void OpenOnlinePage(Type page)
        {
            if (await Connect())
                Frame.Navigate(page);
        }

        //חלון קטן שמבקש מאורח להתחבר, כשהוא לוחץ על החנות או על המפות
        private async void ShowLoginPopup()
        {
            ContentDialog popup = new ContentDialog();
            popup.Title = "Please log in";
            popup.Content = "The shop and the community maps are only for logged in players.";
            popup.PrimaryButtonText = "Log in";
            popup.SecondaryButtonText = "Register";
            popup.CloseButtonText = "Not now";

            ContentDialogResult result = await popup.ShowAsync();
            if (result == ContentDialogResult.Primary)
                OpenOnlinePage(typeof(Login));
            if (result == ContentDialogResult.Secondary)
                OpenOnlinePage(typeof(Register));
        }

        //מציגה בפינה מי מחובר, כדי שהשחקן יראה שההתחברות הצליחה.
        //כשמישהו מחובר, הכפתורים של ההתחברות וההרשמה נעלמים, וחוזרים אחרי התנתקות.
        //אצל אורח החנות והמפות חיוורות, כי הן נעולות עד שמתחברים
        private void ShowUser()
        {
            if (GameManager.User != null)
            {
                WelcomeText.Text = "Welcome, " + GameManager.User.UserName + "!";
                WelcomePanel.Visibility = Visibility.Visible;
                AccountBar.Visibility = Visibility.Collapsed;
                ShopButton.Opacity = 1;
                MapsButton.Opacity = 1;
            }
            else
            {
                WelcomePanel.Visibility = Visibility.Collapsed;
                AccountBar.Visibility = Visibility.Visible;
                ShopButton.Opacity = 0.4;
                MapsButton.Opacity = 0.4;
            }
        }

        //התנתקות: השרת שוכח את המשתמש בחיבור הזה, והמשחק מוחק אותו
        private void LogoutLink_Click(object sender, RoutedEventArgs e)
        {
            GameManager.Client.Send("Logout", "");
            GameManager.User = null;
            ShowUser();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(StageSelect)); //מעבר לבחירת השלב. מי שלא התחבר משחק כאורח
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            OpenOnlinePage(typeof(Login)); //מעבר לדף ההתחברות
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            OpenOnlinePage(typeof(Register)); //מעבר לדף ההרשמה
        }

        private void ShopButton_Click(object sender, RoutedEventArgs e)
        {
            if (GameManager.User == null)
                ShowLoginPopup();                 //החנות נעולה לאורח
            else
                Frame.Navigate(typeof(ItemShop)); //מעבר לחנות
        }

        private void LeaderboardButton_Click(object sender, RoutedEventArgs e)
        {
            OpenOnlinePage(typeof(Leaderboard)); //מעבר לטבלת השיאים
        }

        private void MapsButton_Click(object sender, RoutedEventArgs e)
        {
            if (GameManager.User == null)
                ShowLoginPopup();                 //המפות נעולות לאורח
            else
                Frame.Navigate(typeof(MapsPage)); //מעבר לרשימת המפות
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Settings)); //מעבר להגדרות
        }
    }
}
