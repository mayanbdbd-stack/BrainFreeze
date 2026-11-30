using BrainFreeze.Classes;
using DBProject.Models;
using System;
using System.Collections.Generic;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class MapsPage : Page
    {
        public MapsPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובות של השרת
            GameManager.Client.Send("GetMaps", "");              //מבקשים את רשימת המפות (גם כשחוזרים מבונה המפות)
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        //התשובה של השרת: רשימת המפות, או הודעת שגיאה
        private void MessageArrived(string command, string data)
        {
            if (command == "Maps")
            {
                ErrorText.Text = "";
                ShowMaps(JsonSerializer.Deserialize<List<Map>>(data));
            }
            if (command == "MapFailed")
                ErrorText.Text = data;
        }

        //בונה שורה לכל מפה ברשימה
        private void ShowMaps(List<Map> maps)
        {
            MapsList.Children.Clear();

            if (maps.Count == 0)
            {
                TextBlock empty = new TextBlock();
                empty.Text = "No maps yet. Create the first one!";
                empty.Style = (Style)Application.Current.Resources["NormalTextStyle"];
                MapsList.Children.Add(empty);
                return;
            }

            foreach (Map map in maps)
            {
                //בצד שמאל: שם המפה, היוצר והמטרה. בצד ימין: הכפתורים
                Grid row = new Grid();
                row.Margin = new Thickness(0, 6, 0, 6);
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel texts = new StackPanel();
                texts.VerticalAlignment = VerticalAlignment.Center;
                texts.Children.Add(MakeText(map.MapName, true));
                texts.Children.Add(MakeText("by " + map.Creator, false));
                texts.Children.Add(MakeText("Goal: " + map.Goal, false));
                row.Children.Add(texts);

                StackPanel buttons = new StackPanel();
                buttons.Orientation = Orientation.Horizontal;
                buttons.Children.Add(MakeButton("RowPlay", map, PlayButton_Click));
                //עריכה ומחיקה רק למפות של השחקן המחובר
                if (GameManager.User != null && map.UserId == GameManager.User.UserId)
                {
                    buttons.Children.Add(MakeButton("RowEdit", map, EditButton_Click));
                    buttons.Children.Add(MakeButton("RowDelete", map, DeleteButton_Click));
                }
                Grid.SetColumn(buttons, 1);
                row.Children.Add(buttons);

                MapsList.Children.Add(row);
            }
        }

        //יוצרת שורת טקסט (מודגשת אם צריך)
        private TextBlock MakeText(string text, bool bold)
        {
            TextBlock block = new TextBlock();
            block.Text = text;
            block.Style = (Style)Application.Current.Resources["NormalTextStyle"];
            if (bold)
                block.FontWeight = Windows.UI.Text.FontWeights.Bold;
            return block;
        }

        //יוצרת כפתור עגול קטן עם תמונה. המפה נשמרת ב-DataContext (ה-Tag תפוס בשביל התמונה הסדוקה)
        private Button MakeButton(string picture, Map map, RoutedEventHandler click)
        {
            Button button = new Button();
            button.Style = (Style)Application.Current.Resources["FrostButtonStyle"];
            button.Width = 56;
            button.Height = 56;
            button.Margin = new Thickness(4, 0, 4, 0);
            button.DataContext = map;
            button.Content = new Image { Source = new BitmapImage(new Uri("ms-appx:///Assets/Buttons/" + picture + ".png")) };
            button.Tag = new Image { Source = new BitmapImage(new Uri("ms-appx:///Assets/Buttons/" + picture + "Cracked.png")) };
            button.Click += click;
            return button;
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            Map map = (Map)((Button)sender).DataContext;
            Frame.Navigate(typeof(GamePage), map); //משחקים במפה
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            Map map = (Map)((Button)sender).DataContext;
            Frame.Navigate(typeof(BuilderPage), map); //עריכת המפה בבונה המפות
        }

        //קודם שואלים את השחקן, ורק אם אישר שולחים לשרת למחוק
        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            Map map = (Map)((Button)sender).DataContext;

            ContentDialog dialog = new ContentDialog();
            dialog.Title = "Delete the map " + map.MapName + "?";
            dialog.PrimaryButtonText = "Delete";
            dialog.CloseButtonText = "Cancel";

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                GameManager.Client.Send("DeleteMap", map.MapId.ToString());
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.Navigate(typeof(BuilderPage), null); //מפה חדשה
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף הקודם
        }
    }
}
