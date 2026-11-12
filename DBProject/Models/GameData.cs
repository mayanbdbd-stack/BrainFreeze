namespace DBProject.Models
{
    //נתוני המשחק של משתמש: שורה בטבלה GameData
    public class GameData
    {
        public int UserId { get; set; }   //של איזה משתמש הנתונים (מפתח זר לטבלה User)
        public int MaxLevel { get; set; } //כמה שלבים פתוחים לשחקן (מ-1 עד 12)
        public int Money { get; set; }    //המטבעות של השחקן
    }
}
