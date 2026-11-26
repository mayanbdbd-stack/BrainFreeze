using BrainFreeze.Classes;
using DBProject.Models;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class ForgotPassword : Page
    {
        public ForgotPassword()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובות של השרת
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף ההתחברות
        }

        //החלפת סיסמה: שולחת לשרת את שם המשתמש, האימייל והסיסמה החדשה.
        //השרת מחליף את הסיסמה רק אם שם המשתמש והאימייל מתאימים
        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            string newPassword = NewPasswordInput.Password;

            if (newPassword.Length < 4)
                ErrorText.Text = "The password must be at least 4 characters.";
            else if (newPassword != ConfirmPasswordInput.Password)
                ErrorText.Text = "The two passwords are not the same.";
            else
            {
                User user = new User();
                user.UserName = UsernameInput.Text;
                user.UserMail = MailInput.Text;
                user.UserPassword = newPassword; //הסיסמה החדשה
                GameManager.Client.Send("ResetPassword", JsonSerializer.Serialize(user));
            }
        }

        //התשובה של השרת
        private void MessageArrived(string command, string data)
        {
            if (command == "ResetOk")
                Frame.GoBack();        //הסיסמה הוחלפה: חזרה לדף ההתחברות
            else if (command == "ResetFailed")
                ErrorText.Text = data; //למשל: שם המשתמש והאימייל לא מתאימים
        }
    }
}
