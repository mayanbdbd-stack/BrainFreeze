using DBProject;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BadIceCream.Pages
{
    public sealed partial class ForgotPassword : Page
    {
        public ForgotPassword()
        {
            this.InitializeComponent();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף ההתחברות
        }

        //החלפת סיסמה: אם שם המשתמש והאימייל מתאימים, שומרת את הסיסמה החדשה
        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            string newPassword = NewPasswordInput.Password;

            if (newPassword.Length < 4)
                ErrorText.Text = "The password must be at least 4 characters.";
            else if (newPassword != ConfirmPasswordInput.Password)
                ErrorText.Text = "The two passwords are not the same.";
            else if (!DataBase.ResetPassword(UsernameInput.Text, MailInput.Text, newPassword))
                ErrorText.Text = "This username and email don't match.";
            else
                Frame.GoBack(); //הסיסמה הוחלפה: חזרה לדף ההתחברות
        }
    }
}
