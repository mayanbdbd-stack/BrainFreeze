using BrainFreeze.Classes;
using DBProject.Models;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class Login : Page
    {
        public Login()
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
            Frame.GoBack(); //חזרה לתפריט
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Register)); //מעבר לדף ההרשמה
        }

        //התחברות: שולחת לשרת את שם המשתמש והסיסמה. השרת בודק אותם במסד הנתונים ועונה
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            User user = new User();
            user.UserName = UsernameInput.Text;
            user.UserPassword = PasswordInput.Password;
            GameManager.Client.Send("Login", JsonSerializer.Serialize(user));
        }

        //התשובה של השרת
        private void MessageArrived(string command, string data)
        {
            if (command == "LoginOk")
            {
                User user = JsonSerializer.Deserialize<User>(data); //המשתמש ונתוני המשחק שלו
                user.UserPassword = PasswordInput.Password;          //שומרים את הסיסמה רק במשחק, כדי להתחבר מחדש אם החיבור נקטע
                GameManager.User = user;                            //מעכשיו המשחק יודע מי השחקן
                Frame.Navigate(typeof(MenuPage));                   //מעבר לתפריט
            }
            else if (command == "LoginFailed")
            {
                ErrorText.Text = data; //השרת שולח מה לא בסדר
            }
        }

        private void ForgotPasswordLink_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(ForgotPassword)); //מעבר לדף שחזור הסיסמה
        }
    }
}
