using BrainFreeze.Classes;
using DBProject;
using DBProject.Models;
using GameEngine.GameServices;
using System;
using System.Text.Json;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class ItemShop : Page
    {
        bool buying; //true בזמן שמחכים לתשובה של השרת על קנייה (כדי להשמיע צליל רק כשהקנייה הצליחה)

        public ItemShop()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            //בלי שחקן מחובר אין חנות: רק הודעה, בלי כרטיסים
            if (GameManager.User == null)
            {
                ErrorText.Text = "Log in to use the shop.";
                return;
            }

            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובות של השרת
            GameManager.Client.Send("GetShop", "");              //מבקשים מה השחקן קנה וכמה מטבעות יש לו
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            if (GameManager.User != null)
                GameManager.Client.MessageArrived -= MessageArrived;
        }

        //התשובה של השרת: מצב החנות, או הודעה שהקנייה נכשלה
        private void MessageArrived(string command, string data)
        {
            if (command == "Shop")
            {
                ShopState shop = JsonSerializer.Deserialize<ShopState>(data);
                GameManager.User.GameData = shop.GameData; //המשחק ישתמש בבחירה ובמטבעות החדשים
                ErrorText.Text = "";
                if (buying)
                    SoundPlayer.Play("Coin.wav"); //הקנייה הצליחה
                buying = false;
                ShowShop(shop);
            }
            if (command == "BuyFailed")
            {
                ErrorText.Text = data;
                buying = false;
            }
        }

        //בונה מחדש את שתי השורות: כרטיס לכל מוצר ברשימה
        private void ShowShop(ShopState shop)
        {
            CoinsText.Text = "Coins: " + shop.GameData.Money;
            CharactersRow.Children.Clear();
            BackgroundsRow.Children.Clear();

            foreach (Product product in Products.All)
            {
                if (product.Kind == "Background")
                    BackgroundsRow.Children.Add(MakeCard(product, shop, shop.GameData.CurrentBackgroundId));
                else
                    CharactersRow.Children.Add(MakeCard(product, shop, shop.GameData.CurrentCharacterId)); //Flavor או Skin
            }
        }

        //יוצרת כרטיס לבן: תמונה, שם, הסבר קצר וכפתור
        private Border MakeCard(Product product, ShopState shop, int currentId)
        {
            StackPanel card = new StackPanel();

            //התמונה של המוצר: דמות 60x60, רקע בגובה 60
            Image picture = new Image();
            picture.Source = new BitmapImage(new Uri("ms-appx:///Assets/" + product.Picture));
            picture.Height = 60;
            if (product.Kind == "Background")
                picture.Stretch = Stretch.UniformToFill;
            else
                picture.Width = 60;
            card.Children.Add(picture);

            TextBlock name = new TextBlock();
            name.Text = product.ProductName;
            name.Style = (Style)Application.Current.Resources["NormalTextStyle"];
            name.HorizontalAlignment = HorizontalAlignment.Center;
            name.Margin = new Thickness(0, 8, 0, 0);
            card.Children.Add(name);

            TextBlock about = new TextBlock();
            about.Text = Describe(product);
            about.Style = (Style)Application.Current.Resources["NormalTextStyle"];
            about.FontSize = 14;
            about.HorizontalAlignment = HorizontalAlignment.Center;
            about.Margin = new Thickness(0, 0, 0, 8);
            card.Children.Add(about);

            //איזה כפתור: קנייה, שימוש, או "בשימוש" (אפור ולא לחיץ)
            bool owned = product.ProductPrice == 0 || shop.Owned.Contains(product.ProductId);
            if (product.ProductId == currentId)
                card.Children.Add(MakeButton("In use", false, product.ProductId, null));
            else if (owned)
                card.Children.Add(MakeButton("Use", true, product.ProductId, UseButton_Click));
            else
                card.Children.Add(MakeButton("Buy " + product.ProductPrice, true, product.ProductId, BuyButton_Click));

            Border border = new Border();
            border.Style = (Style)Application.Current.Resources["CardStyle"];
            border.Child = card;
            return border;
        }

        //יוצרת כפתור ממתק: תמונה ירוקה (או אפורה כשהוא לא לחיץ) עם טקסט מעליה. מספר המוצר נשמר ב-Tag
        private Button MakeButton(string text, bool enabled, int productId, RoutedEventHandler click)
        {
            string picture = "ButtonGreen";
            if (!enabled)
                picture = "ButtonGray";

            Grid grid = new Grid();
            grid.Width = 120;
            grid.Height = 58;
            grid.Children.Add(new Image { Source = new BitmapImage(new Uri("ms-appx:///Assets/Buttons/" + picture + ".png")) });
            TextBlock label = new TextBlock();
            label.Text = text;
            label.Style = (Style)Application.Current.Resources["ButtonTextStyle"];
            grid.Children.Add(label);

            Button button = new Button();
            button.Style = (Style)Application.Current.Resources["ImageButtonStyle"];
            button.HorizontalAlignment = HorizontalAlignment.Center;
            button.IsEnabled = enabled;
            button.Tag = productId;
            button.Content = grid;
            if (click != null)
                button.Click += click;
            return button;
        }

        //הסבר של שורה אחת: מה המוצר עושה במשחק
        private string Describe(Product product)
        {
            if (product.Kind == "Skin")
                return "Looks only";

            switch (product.ProductId)
            {
                case Products.Chocolate: return "Faster";
                case Products.Strawberry: return "Extra life";
                case Products.Night: return "Dark, 2x coins";
                case Products.Candy: return "1 minute, 2x points";
                default: return "Free";
            }
        }

        private void BuyButton_Click(object sender, RoutedEventArgs e)
        {
            int productId = (int)((Button)sender).Tag;
            buying = true;
            GameManager.Client.Send("BuyProduct", productId.ToString()); //השרת יחזיר Shop או BuyFailed
        }

        private void UseButton_Click(object sender, RoutedEventArgs e)
        {
            int productId = (int)((Button)sender).Tag;
            GameManager.Client.Send("SelectProduct", productId.ToString());
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף הקודם
        }
    }
}
