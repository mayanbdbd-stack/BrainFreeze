namespace DBProject.Models
{
    //משתמש במשחק: שורה בטבלה User
    public class User
    {
        public int UserId { get; set; }          //המספר של המשתמש (המפתח הראשי)
        public string UserName { get; set; }     //שם המשתמש
        public string UserPassword { get; set; } //הסיסמה
        public string UserMail { get; set; }     //האימייל (בודקים אותו כששוכחים את הסיסמה)
        public GameData GameData { get; set; }   //נתוני המשחק של המשתמש (מהטבלה GameData)
    }
}
