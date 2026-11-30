using BrainFreeze.Classes;
using DBProject;
using DBProject.Models;
using System;
using System.Text.Json;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace BrainFreeze.Pages
{
    public sealed partial class BuilderPage : Page
    {
        const int SquareSize = 40; //גודל משבצת בלוח, כמו במשחק

        //כל סוגי המשבצות: האות במפה (MapChecker.Letters), השם שלה, והתמונה שלה (באותו סדר)
        string[] names = { "Eraser", "Wall", "Ice", "Banana", "Grapes", "Snowflake", "Water", "Puddle", "Exit", "Cone",
                           "Player", "Runner", "Chaser", "Ice Breaker", "Owl", "Bandit", "Penguin", "Leapfrog", "Mimic", "Yeti" };
        string[] pictures = { "Eraser", "Wall", "IceBlock", "Banana", "Grapes", "Snowflake", "Water", "Puddle", "ExitClosed", "Cone",
                              "VanillaDown", "Runner", "Chaser", "IceBreaker", "Owl", "Bandit", "Penguin", "Leapfrog", "Mimic", "Yeti" };

        char[,] squares = new char[MapChecker.Rows, MapChecker.Cols];   //המפה: אות בכל משבצת
        Image[,] images = new Image[MapChecker.Rows, MapChecker.Cols];  //התמונה של כל משבצת בלוח
        char selected = '#'; //המשבצת שנבחרה בלוח הכלים
        int mapId = 0;       //0 = מפה חדשה. במפה שעורכים זה המספר שלה, כדי שהשמירה תעדכן אותה

        public BuilderPage()
        {
            this.InitializeComponent();
            GoalBox.ItemsSource = MapChecker.Goals; //6 המטרות ברשימה

            //יוצרים תמונה ריקה בכל משבצת של הלוח
            for (int row = 0; row < MapChecker.Rows; row++)
            {
                for (int col = 0; col < MapChecker.Cols; col++)
                {
                    Image image = new Image();
                    image.Width = SquareSize;
                    image.Height = SquareSize;
                    Canvas.SetLeft(image, col * SquareSize);
                    Canvas.SetTop(image, row * SquareSize);
                    Board.Children.Add(image);
                    images[row, col] = image;
                }
            }
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובה של השרת

            Map map = e.Parameter as Map; //המפה לעריכה, או null למפה חדשה
            if (map == null)
            {
                //מפה חדשה: ריקה, והמטרה Collect
                GoalBox.SelectedItem = "Collect";
                ClearMap();
            }
            else
            {
                //עריכה: מעתיקים את המפה ללוח
                mapId = map.MapId;
                NameInput.Text = map.MapName;
                GoalBox.SelectedItem = map.Goal;
                string[] rows = map.MapText.Split('\n');
                for (int row = 0; row < MapChecker.Rows; row++)
                {
                    for (int col = 0; col < MapChecker.Cols; col++)
                    {
                        squares[row, col] = rows[row][col];
                        ShowSquare(row, col);
                    }
                }
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            GameManager.Client.MessageArrived -= MessageArrived;
        }

        //מציגה בלוח את התמונה של משבצת אחת
        private void ShowSquare(int row, int col)
        {
            char letter = squares[row, col];
            if (letter == '.')
            {
                images[row, col].Source = null; //משבצת ריקה: רואים את הרקע
            }
            else
            {
                int index = MapChecker.Letters.IndexOf(letter);
                images[row, col].Source = new BitmapImage(new Uri("ms-appx:///Assets/Game/" + pictures[index] + ".png"));
            }
        }

        //כל המשבצות ריקות
        private void ClearMap()
        {
            for (int row = 0; row < MapChecker.Rows; row++)
            {
                for (int col = 0; col < MapChecker.Cols; col++)
                {
                    squares[row, col] = '.';
                    ShowSquare(row, col);
                }
            }
        }

        //בונה את המפה כטקסט: 12 שורות של 18 אותיות, עם '\n' בין השורות
        private string BuildMapText()
        {
            string text = "";
            for (int row = 0; row < MapChecker.Rows; row++)
            {
                for (int col = 0; col < MapChecker.Cols; col++)
                {
                    text += squares[row, col];
                }
                if (row < MapChecker.Rows - 1)
                    text += "\n";
            }
            return text;
        }

        //לחיצה על משבצת בלוח הכלים: בוחרים אותה
        private void TileButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = (Button)sender;
            selected = button.Tag.ToString()[0];
            SelectedText.Text = "Selected: " + names[MapChecker.Letters.IndexOf(selected)];
        }

        //שמה את המשבצת שנבחרה במקום שהעכבר נמצא בו בלוח
        private void PaintSquare(Point point)
        {
            int row = (int)(point.Y / SquareSize);
            int col = (int)(point.X / SquareSize);
            if (point.X < 0 || point.Y < 0 || row >= MapChecker.Rows || col >= MapChecker.Cols)
                return; //מחוץ ללוח

            //יש רק שחקן אחד: מוחקים את השחקן הקודם
            if (selected == 'P')
            {
                for (int r = 0; r < MapChecker.Rows; r++)
                {
                    for (int c = 0; c < MapChecker.Cols; c++)
                    {
                        if (squares[r, c] == 'P')
                        {
                            squares[r, c] = '.';
                            ShowSquare(r, c);
                        }
                    }
                }
            }

            squares[row, col] = selected;
            ShowSquare(row, col);
        }

        //לחיצה על הלוח: שמים משבצת
        private void Board_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            PaintSquare(e.GetCurrentPoint(Board).Position);
        }

        //גרירה על הלוח עם הכפתור לחוץ: ממשיכים לצייר
        private void Board_PointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (e.GetCurrentPoint(Board).Properties.IsLeftButtonPressed)
                PaintSquare(e.GetCurrentPoint(Board).Position);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearMap();
        }

        //שמירה: בודקים את המפה, ואם היא תקינה שולחים אותה לשרת
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            Map map = new Map();
            map.MapId = mapId;
            map.MapName = NameInput.Text;
            map.Goal = (string)GoalBox.SelectedItem;
            map.MapText = BuildMapText();

            string error = MapChecker.Check(map);
            if (error != "")
            {
                ErrorText.Text = error; //מה לא בסדר במפה
                return;
            }

            ErrorText.Text = "";
            GameManager.Client.Send("SaveMap", JsonSerializer.Serialize(map));
        }

        //התשובה של השרת
        private void MessageArrived(string command, string data)
        {
            if (command == "MapSaved")
                Frame.GoBack();      //חזרה לרשימת המפות
            else if (command == "MapFailed")
                ErrorText.Text = data; //השרת שולח מה לא בסדר
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Frame.GoBack(); //חזרה לדף הקודם
        }
    }
}
