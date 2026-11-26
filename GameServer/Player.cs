using DBProject.Models;
using System;

namespace GameServer
{
    //לקוח שמחובר לשרת
    public class Player
    {
        public Guid Guid { get; set; }          //המזהה של החיבור (WatsonTcp שולח לפיו)
        public string IpPort { get; set; }      //הכתובת של הלקוח (רק להדפסה)
        public User User { get; set; }          //המשתמש שהתחבר בחיבור הזה (null עד שהוא מתחבר עם שם וסיסמה)
        public int Stage { get; set; }          //השלב שהשחקן משחק עכשיו (מ-1 עד 12), או 0 אם הוא לא באמצע שלב
        public DateTime StageStart { get; set; } //מתי השלב התחיל, לפי שעון השרת
    }
}
