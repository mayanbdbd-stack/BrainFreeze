namespace DBProject.Models
{
    //שורה בטבלת השיאים: כמה שלבים השחקן עבר, ובכמה זמן
    public class HighScore
    {
        public string UserName { get; set; }  //שם השחקן
        public int StagesCleared { get; set; } //כמה שלבים שונים הוא ניצח
        public int TotalSeconds { get; set; }  //הזמן הכי טוב בכל שלב שעבר, מחוברים יחד (בשניות)
    }
}
