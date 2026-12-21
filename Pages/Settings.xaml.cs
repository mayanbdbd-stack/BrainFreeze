using GameEngine.GameServices;
using Windows.Storage;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;

namespace BrainFreeze.Pages
{
    //דף ההגדרות: צליל דלוק/כבוי, מוזיקה דלוקה/כבויה ועוצמת המוזיקה.
    //הבחירות נשמרות במחשב, והמשחק טוען אותן כשהוא נפתח (App.LoadSoundSettings)
    public sealed partial class Settings : Page
    {
        public Settings()
        {
            this.InitializeComponent();

            //הכפתורים והעוצמה מראים את המצב הנוכחי
            ShowButtons();
            VolumeSlider.Value = MusicPlayer.Volume;
            VolumeSlider.ValueChanged += VolumeSlider_ValueChanged; //נרשמים רק אחרי שהעוצמה הנוכחית הוצגה
        }

        //מציגה את הכפתור הנכון: דלוק או כבוי
        private void ShowButtons()
        {
            if (SoundPlayer.IsOn)
            {
                SoundOnButton.Visibility = Visibility.Visible;
                SoundOffButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                SoundOnButton.Visibility = Visibility.Collapsed;
                SoundOffButton.Visibility = Visibility.Visible;
            }

            if (MusicPlayer.IsOn)
            {
                MusicOnButton.Visibility = Visibility.Visible;
                MusicOffButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                MusicOnButton.Visibility = Visibility.Collapsed;
                MusicOffButton.Visibility = Visibility.Visible;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף הקודם
        }

        //מדליקה או מכבה את הצלילים של המשחק
        private void SoundButton_Click(object sender, RoutedEventArgs e)
        {
            SoundPlayer.IsOn = !SoundPlayer.IsOn;
            ApplicationData.Current.LocalSettings.Values["Sound"] = SoundPlayer.IsOn; //נשמר גם לפעם הבאה
            ShowButtons();
        }

        //מדליקה או מכבה את המוזיקה
        private void MusicButton_Click(object sender, RoutedEventArgs e)
        {
            if (MusicPlayer.IsOn)
                MusicPlayer.Pause();
            else
                MusicPlayer.Play("Music.mp3");
            ApplicationData.Current.LocalSettings.Values["Music"] = MusicPlayer.IsOn; //נשמר גם לפעם הבאה
            ShowButtons();
        }

        //השחקן הזיז את העוצמה של המוזיקה
        private void VolumeSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            MusicPlayer.Volume = e.NewValue;
            ApplicationData.Current.LocalSettings.Values["Volume"] = e.NewValue; //נשמר גם לפעם הבאה
        }
    }
}
