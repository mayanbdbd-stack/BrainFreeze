namespace DBProject.Models
{
    //מפה שמשתמש בנה בבונה השלבים: שורה בטבלה Maps
    public class Map
    {
        public int MapId { get; set; }      //המספר של המפה (המפתח הראשי). 0 = מפה חדשה שעוד לא נשמרה
        public int UserId { get; set; }     //מי בנה אותה (מפתח זר לטבלה User)
        public string Creator { get; set; } //שם המשתמש שבנה אותה (לתצוגה ברשימת המפות)
        public string MapName { get; set; } //השם שהמשתמש נתן למפה
        public string Goal { get; set; }    //המטרה, כמו בשלבים: Collect, DeepFreeze, Escape, Survive, Protect או Yeti
        public string MapText { get; set; } //המפה עצמה: 12 שורות של 18 אותיות, עם '\n' בין השורות (אותן אותיות כמו ב-Stages.cs)
    }
}
