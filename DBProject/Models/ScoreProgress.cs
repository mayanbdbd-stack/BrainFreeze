namespace DBProject.Models
{
    //עדכון ניקוד באמצע שלב: הלקוח שולח אותו בכל פעם שהניקוד משתנה
    public class ScoreProgress
    {
        public int RoundId { get; set; }        //מספר הסיבוב
        public int StageNumber { get; set; }    //השלב (מ-1 עד 12)
        public int Sequence { get; set; }       //מספר העדכון בסיבוב (1, 2, 3...) כדי שהשרת יזהה עדכון כפול או ישן
        public int Score { get; set; }          //הניקוד עכשיו
        public int Lives { get; set; }          //כמה חיים נשארו
        public int ElapsedSeconds { get; set; } //כמה שניות עברו מתחילת השלב
    }
}
