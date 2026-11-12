namespace DBProject.Models
{
    //שורה בטבלת השיאים: שם השחקן וסכום השיאים שלו בכל השלבים
    public class HighScore
    {
        public string UserName { get; set; } //שם השחקן
        public int TotalScore { get; set; }  //השיא בכל שלב, מחוברים יחד
    }
}
