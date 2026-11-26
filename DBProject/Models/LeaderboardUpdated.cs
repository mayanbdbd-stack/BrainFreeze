using System.Collections.Generic;

namespace DBProject.Models
{
    //טבלת השיאים החדשה: השרת שולח אותה לכל השחקנים המחוברים אחרי כל שינוי
    public class LeaderboardUpdated
    {
        public int Version { get; set; }                                    //מספר הגרסה: הלקוח מציג רק גרסה חדשה יותר ממה שכבר מוצג
        public List<HighScore> Entries { get; set; } = new List<HighScore>(); //5 המקומות הראשונים
    }
}
