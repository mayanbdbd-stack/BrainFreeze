using System.Collections.Generic;

namespace DBProject.Models
{
    //מה השחקן רואה בחנות: מה הוא קנה, וכמה מטבעות יש לו ובמה הוא משתמש עכשיו.
    //השרת שולח את זה בפקודה "Shop" אחרי כל בקשה, קנייה או בחירה
    public class ShopState
    {
        public List<int> Owned { get; set; } = new List<int>(); //המספרים של המוצרים שהשחקן קנה
        public GameData GameData { get; set; }                  //המטבעות, הדמות והרקע שנבחרו
    }
}
