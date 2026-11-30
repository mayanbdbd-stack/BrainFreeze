using GameEngine.GameObjects;
using GameEngine.GameServices;
using Windows.UI.Xaml.Controls;

namespace BrainFreeze.Classes
{
    //החושך של רקע Night: תמונה שחורה גדולה עם חור שקוף באמצע, שזזה יחד עם השחקן. יורש מ-GameObject של המנוע
    public class Darkness : GameObject
    {
        public Darkness(Scene scene)
            : base(scene, "Game/Darkness.png", 0, 0)
        {
            Image.Width = 1440;          //גדול פי 2 מהלוח, כדי שהחושך יכסה את כל הלוח גם כשהשחקן בפינה
            Image.Height = 960;
            Canvas.SetZIndex(Image, 10); //מעל כל העצמים
            Collisional = false;         //אי אפשר להתנגש בחושך
        }

        //שמה את מרכז החושך (החור) על מרכז השחקן. הלוח קורא לפעולה הזו בכל טיק
        public void Follow(GameObject player)
        {
            _X = Canvas.GetLeft(player.Image) + GameBoard.Size / 2 - 720; //מרכז השחקן פחות חצי מרוחב החושך
            _Y = Canvas.GetTop(player.Image) + GameBoard.Size / 2 - 480;  //מרכז השחקן פחות חצי מגובה החושך
            Render(); //המנוע מזיז את התמונה למקום החדש
        }
    }
}
