namespace DBProject.Models
{
    //מוצר בחנות: שורה בטבלה Product
    public class Product
    {
        public int ProductId { get; set; }      //המספר של המוצר (המפתח הראשי)
        public string ProductName { get; set; } //השם בחנות, למשל Chocolate
        public int ProductPrice { get; set; }   //המחיר במטבעות (0 = חינם, כולם מקבלים אותו)
        public string Kind { get; set; }        //"Flavor" (טעם של גלידה), "Skin" (תמונה של חבר) או "Background" (רקע)
        public string Picture { get; set; }     //התמונה מתוך Assets, למשל Game/ChocolateDown.png או Skins/Dana.png

        public Product(int productId, string productName, int productPrice, string kind, string picture)
        {
            ProductId = productId;
            ProductName = productName;
            ProductPrice = productPrice;
            Kind = kind;
            Picture = picture;
        }
    }
}
