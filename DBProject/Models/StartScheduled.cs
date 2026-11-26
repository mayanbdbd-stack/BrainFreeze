using System;

namespace DBProject.Models
{
    //התחלת סיבוב: השרת שולח לכל מי שבחדר באיזה שלב משחקים ומתי מתחילים (לפי שעון השרת)
    public class StartScheduled
    {
        public int RoundId { get; set; }          //מספר הסיבוב
        public int StageNumber { get; set; }      //השלב (מ-1 עד 12)
        public DateTime StartAtUtc { get; set; }  //מתי מתחילים, בשעון השרת
        public DateTime ServerNowUtc { get; set; } //מה השעה בשרת כשההודעה נשלחה (כדי לחשב כמה לחכות)
    }
}
