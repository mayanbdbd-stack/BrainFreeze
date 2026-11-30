using BrainFreeze.Classes;
using DBProject.Models;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class Register : Page
    {
        public Register()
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
            Frame.GoBack(); //חזרה לדף הקודם
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Login)); //מעבר לדף ההתחברות
        }

        //הרשמה: בודקת את הפרטים ושולחת אותם לשרת. השרת בודק אותם שוב ושומר את המשתמש החדש
        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string userName = UsernameInput.Text;
            string mail = MailInput.Text;
            string password = PasswordInput.Password;

            if (userName.Length < 3 || userName.Length > 12)
                ErrorText.Text = "The username must be 3 to 12 characters.";
            else if (!User.IsValidMail(mail))
                ErrorText.Text = "Please enter a real email, like name@mail.com.";
            else if (password.Length < 4)
                ErrorText.Text = "The password must be at least 4 characters.";
            else if (password != ConfirmPasswordInput.Password)
                ErrorText.Text = "The two passwords are not the same.";
            else
            {
                User user = new User();
                user.UserName = userName;
                user.UserPassword = password;
                user.UserMail = mail;
                GameManager.Client.Send("Register", JsonSerializer.Serialize(user));
            }
        }

        //התשובה של השרת
        private void MessageArrived(string command, string data)
        {
            if (command == "LoginOk")
            {
                //נרשמת ומחובר
                User user = JsonSerializer.Deserialize<User>(data);
                user.UserPassword = PasswordInput.Password; //שומרים את הסיסמה רק במשחק, כדי להתחבר מחדש אם החיבור נקטע
                GameManager.User = user;
                Frame.Navigate(typeof(MenuPage));           //מעבר לתפריט
            }
            else if (command == "RegisterFailed")
            {
                ErrorText.Text = data; //למשל: שם המשתמש תפוס
            }
        }
    }
}
