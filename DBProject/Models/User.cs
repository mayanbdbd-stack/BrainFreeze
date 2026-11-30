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

        //בודקת שהאימייל בנוי נכון, למשל name@mail.com: בלי רווחים, בדיוק @ אחד עם משהו לפניו,
        //ואחרי ה-@ נקודה שיש משהו לפניה ואחריה. המשחק והשרת משתמשים באותה בדיקה
        public static bool IsValidMail(string mail)
        {
            if (mail == null || mail.Contains(" "))
                return false;

            int at = mail.IndexOf('@');
            if (at <= 0 || at != mail.LastIndexOf('@'))
                return false; //אין @, אין כלום לפניו, או שיש יותר מ-@ אחד

            int dot = mail.LastIndexOf('.');
            return dot > at + 1 && dot < mail.Length - 1; //יש נקודה אחרי ה-@ (לא צמודה אליו), ולא בסוף
        }
    }
}
