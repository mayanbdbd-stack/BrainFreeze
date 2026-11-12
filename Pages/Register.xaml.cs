using BadIceCream.Classes;
using DBProject;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BadIceCream.Pages
{
    public sealed partial class Register : Page
    {
        public Register()
        {
            this.InitializeComponent();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף הקודם
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(Login)); //מעבר לדף ההתחברות
        }

        //הרשמה: בודקת את הפרטים, שומרת את המשתמש החדש במסד הנתונים ומחברת אותו
        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string userName = UsernameInput.Text;
            string mail = MailInput.Text;
            string password = PasswordInput.Password;

            if (userName.Length < 3 || userName.Length > 12)
                ErrorText.Text = "The username must be 3 to 12 characters.";
            else if (!mail.Contains("@"))
                ErrorText.Text = "Please enter a real email.";
            else if (password.Length < 4)
                ErrorText.Text = "The password must be at least 4 characters.";
            else if (password != ConfirmPasswordInput.Password)
                ErrorText.Text = "The two passwords are not the same.";
            else if (DataBase.UserExists(userName))
                ErrorText.Text = "This username is taken. Please choose another one.";
            else
            {
                DataBase.AddUser(userName, password, mail);
                GameManager.User = DataBase.Login(userName, password); //המשתמש החדש מחובר
                Frame.Navigate(typeof(MenuPage));                      //מעבר לתפריט
            }
        }
    }
}
