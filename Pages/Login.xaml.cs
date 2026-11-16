using BrainFreeze.Classes;
using DBProject;
using DBProject.Models;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BrainFreeze.Pages
{
    public sealed partial class Login : Page
    {
        public Login()
        {
            this.InitializeComponent();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לתפריט
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Register)); //מעבר לדף ההרשמה
        }

        //התחברות: בודקת את שם המשתמש והסיסמה במסד הנתונים
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            User user = DataBase.Login(UsernameInput.Text, PasswordInput.Password);
            if (user == null)
            {
                ErrorText.Text = "Wrong username or password.";
                return;
            }

            GameManager.User = user;          //מעכשיו המשחק יודע מי השחקן
            Frame.Navigate(typeof(MenuPage)); //מעבר לתפריט
        }

        private void ForgotPasswordLink_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(ForgotPassword)); //מעבר לדף שחזור הסיסמה
        }
    }
}
