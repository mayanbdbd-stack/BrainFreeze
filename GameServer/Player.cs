using DBProject.Models;
using System;

namespace GameServer
{
    //לקוח שמחובר לשרת
    public class Player
    {
        public Guid Guid { get; set; }        //המזהה של החיבור (WatsonTcp שולח לפיו)
        public string IpPort { get; set; }    //הכתובת של הלקוח (רק להדפסה)
        public User User { get; set; }        //המשתמש שהתחבר בחיבור הזה (null עד שהוא מתחבר עם שם וסיסמה)
        public bool InRound { get; set; }     //האם הוא משחק עכשיו בסיבוב
        public int LastSequence { get; set; } //מספר עדכון הניקוד האחרון שהתקבל ממנו בסיבוב
        public int LastScore { get; set; }    //הניקוד האחרון שהתקבל ממנו בסיבוב
    }
}
