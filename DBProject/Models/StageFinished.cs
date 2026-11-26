namespace DBProject.Models
{
    //סוף שלב: הלקוח שולח אותו פעם אחת, כשהשלב נגמר
    public class StageFinished
    {
        public int RoundId { get; set; }        //מספר הסיבוב
        public int StageNumber { get; set; }    //השלב (מ-1 עד 12)
        public bool Won { get; set; }           //true אם השחקן ניצח
        public int Score { get; set; }          //הניקוד הסופי
        public int ElapsedSeconds { get; set; } //כמה שניות נמשך השלב
    }
}
