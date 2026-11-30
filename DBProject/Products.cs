using DBProject.Models;
using System.Collections.Generic;

namespace DBProject
{
    //כל המוצרים בחנות. המשחק מציג אותם בחנות, והשרת שומר אותם בטבלה Product.
    //כדי להוסיף חבר כדמות: שמים את התמונה שלו ב-Assets/Skins (PNG עגול עם רקע שקוף, 120x120),
    //מוסיפים אותה ל-BrainFreeze.csproj (Content), ומוסיפים כאן שורה כמו בדוגמה למטה
    public static class Products
    {
        //המספרים של המוצרים שהמשחק צריך להכיר
        public const int Vanilla = 1;    //הדמות שכולם מקבלים
        public const int Chocolate = 2;  //מהירה יותר
        public const int Strawberry = 3; //כדור שני: חיים אחד נוסף בכל שלב
        public const int Ice = 4;        //הרקע שכולם מקבלים
        public const int Night = 5;      //לוח חשוך עם אור סביב השחקן, ומטבעות כפולים
        public const int Candy = 6;      //דקה אחת לשלב, ונקודות כפולות על פירות

        public static List<Product> All = new List<Product>
        {
            new Product(Vanilla, "Vanilla", 0, "Flavor", "Game/VanillaDown.png"),
            new Product(Chocolate, "Chocolate", 50, "Flavor", "Game/ChocolateDown.png"),
            new Product(Strawberry, "Strawberry", 100, "Flavor", "Game/StrawberryDown.png"),
            new Product(Ice, "Ice", 0, "Background", "Backgrounds/Ice.png"),
            new Product(Night, "Night", 80, "Background", "Backgrounds/Night.png"),
            new Product(Candy, "Candy", 150, "Background", "Backgrounds/Candy.png"),

            //תמונות של חברים: רק המראה משתנה, ומשחקים בהן כמו בוניל. המספרים מ-10 והלאה, למשל:
            //new Product(10, "Dana", 30, "Skin", "Skins/Dana.png"),
        };

        //מחזירה את המוצר עם המספר הזה, או null אם אין כזה
        public static Product Find(int productId)
        {
            foreach (Product product in All)
            {
                if (product.ProductId == productId)
                    return product;
            }
            return null;
        }
    }
}
