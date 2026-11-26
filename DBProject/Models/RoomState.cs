using System.Collections.Generic;

namespace DBProject.Models
{
    //מצב החדר: מי בחדר, מי המארח (בוחר את השלב ומתחיל), והאם סיבוב משחק רץ עכשיו.
    //השרת שולח אותו לכל מי שבחדר בפקודה "RoomUpdated"
    public class RoomState
    {
        public List<string> Players { get; set; } = new List<string>(); //שמות השחקנים בחדר, לפי סדר ההצטרפות
        public string Host { get; set; }                                  //שם המארח: השחקן הראשון בחדר
        public bool Playing { get; set; }                                 //true אם סיבוב רץ עכשיו
    }
}
