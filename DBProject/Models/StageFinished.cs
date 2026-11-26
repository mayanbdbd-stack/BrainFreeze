namespace DBProject.Models
{
    //סוף שלב: המשחק שולח אותו לשרת פעם אחת, כשהשלב נגמר.
    //את הזמן השרת מודד בעצמו (מההודעה StageStarted), כדי שאי אפשר יהיה לזייף זמן מהיר
    public class StageFinished
    {
        public int StageNumber { get; set; } //השלב (מ-1 עד 12)
        public bool Won { get; set; }        //true אם השחקן ניצח
        public int Score { get; set; }       //הניקוד הסופי (ממנו מקבלים מטבעות)
    }
}
