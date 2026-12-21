using BrainFreeze.Classes;
using DBProject.Models;
using System;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BrainFreeze.Pages
{
    //חלון החיבור לשרת: השחקן מקליד את כתובת ה-IP של השרת, והמשחק מתחבר אליו
    public sealed partial class ConnectDialog : ContentDialog
    {
        public static bool IsOpen { get; set; } //כדי שלא ייפתחו שני חלונות חיבור באותו זמן

        public ConnectDialog(bool lost)
        {
            this.InitializeComponent();

            //הכתובת האחרונה שהשחקן הקליד נשמרת במחשב, כדי שלא יצטרך להקליד אותה שוב
            object lastIp = ApplicationData.Current.LocalSettings.Values["ServerIp"];
            if (lastIp != null)
                ServerIpInput.Text = lastIp.ToString();
            else
                ServerIpInput.Text = "127.0.0.1"; //השרת על המחשב הזה

            if (lost)
                InfoText.Text = "The connection to the server was lost. Connect again:";
        }

        private async void ConnectButton_Click(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            //החלון נשאר פתוח עד שהחיבור מצליח (Deferral = מחכים לפעולה האסינכרונית לפני שהחלון נסגר)
            ContentDialogButtonClickDeferral deferral = args.GetDeferral();
            string ip = ServerIpInput.Text.Trim();
            ErrorText.Text = "Connecting...";

            try
            {
                Client client = new Client(ip, Client.Port);
                await Task.Run(() => client.Connect()); //מתחברים ברקע, כדי שהמסך לא ייתקע

                GameManager.Client = client;
                client.Disconnected += ServerLost;
                ApplicationData.Current.LocalSettings.Values["ServerIp"] = ip;

                //חיבור מחדש אחרי ניתוק: מתחברים שוב עם השם והסיסמה ששמורים במשחק
                if (GameManager.User != null)
                {
                    User user = new User();
                    user.UserName = GameManager.User.UserName;
                    user.UserPassword = GameManager.User.UserPassword;
                    client.MessageArrived += ResumeAnswer;
                    client.Send("ResumeSession", JsonSerializer.Serialize(user));
                }
            }
            catch (Exception)
            {
                ErrorText.Text = "Can't connect to " + ip + ". Is the server running?";
                args.Cancel = true; //החלון נשאר פתוח
            }
            deferral.Complete();
        }

        //התשובה של השרת לחיבור מחדש
        private void ResumeAnswer(string command, string data)
        {
            if (command == "LoginOk")
            {
                User user = JsonSerializer.Deserialize<User>(data);
                user.UserPassword = GameManager.User.UserPassword; //השרת לא מחזיר סיסמה, אז שומרים את הישנה לחיבור מחדש הבא
                GameManager.User = user;
                GameManager.Client.MessageArrived -= ResumeAnswer;
            }
            else if (command == "LoginFailed")
            {
                GameManager.User = null; //צריך להתחבר שוב בדף ההתחברות
                GameManager.Client.MessageArrived -= ResumeAnswer;
            }
        }

        //החיבור לשרת נקטע: חוזרים לתפריט, והתפריט פותח שוב את חלון החיבור
        private void ServerLost()
        {
            Frame frame = (Frame)Window.Current.Content;
            if (GameManager.User == null && frame.Content is GamePage)
                return; //אורח באמצע שלב לא צריך את השרת, אז הוא ממשיך לשחק

            frame.Navigate(typeof(MenuPage), "lost");
        }
    }
}
