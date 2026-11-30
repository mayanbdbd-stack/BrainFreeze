using DBProject.Models;
using System;
using System.Collections.Generic;

namespace DBProject
{
    //בודקת שאפשר לשחק במפה מבונה השלבים. המשחק בודק לפני השמירה, והשרת בודק שוב (אסור לסמוך על הלקוח)
    public static class MapChecker
    {
        public const int Rows = 12; //שורות במפה
        public const int Cols = 18; //משבצות בכל שורה
        public const string Letters = ".#IFGSW~EKPRCBOTDJMY"; //כל האותיות שמותר לשים במפה (כמו ב-Stages.cs). גם בונה השלבים משתמש בהן
        const string Monsters = "RCBOTDJMY";           //האותיות של המפלצות
        public static string[] Goals = { "Collect", "DeepFreeze", "Escape", "Survive", "Protect", "Yeti" };

        //מחזירה "" אם המפה תקינה, או הודעה שמסבירה מה לא בסדר
        public static string Check(Map map)
        {
            if (map.MapName == null || map.MapName.Trim().Length == 0 || map.MapName.Length > 16)
                return "The map name must be 1 to 16 characters.";
            if (Array.IndexOf(Goals, map.Goal) < 0)
                return "Please choose a goal.";
            if (map.MapText == null)
                return "The map is empty.";

            string[] rows = map.MapText.Split('\n');
            if (rows.Length != Rows)
                return "The map must have 12 rows.";

            //סופרים כל סוג של משבצת, וזוכרים איפה השחקן
            int players = 0, bananas = 0, grapes = 0, exits = 0, cones = 0, yetis = 0, monsters = 0;
            int playerRow = 0, playerCol = 0;
            for (int row = 0; row < Rows; row++)
            {
                if (rows[row].Length != Cols)
                    return "Each row must have 18 squares.";
                for (int col = 0; col < Cols; col++)
                {
                    char letter = rows[row][col];
                    if (Letters.IndexOf(letter) < 0)
                        return "The map has an unknown square.";
                    if (letter == 'P')
                    {
                        players++;
                        playerRow = row;
                        playerCol = col;
                    }
                    if (letter == 'F') bananas++;
                    if (letter == 'G') grapes++;
                    if (letter == 'E') exits++;
                    if (letter == 'K') cones++;
                    if (letter == 'Y') yetis++;
                    if (Monsters.IndexOf(letter) >= 0) monsters++;
                }
            }

            //כללים לכל מפה
            if (players != 1)
                return "Put exactly one player on the map.";
            if (grapes > 0 && bananas == 0)
                return "Grapes come after the bananas, so put at least one banana.";

            //כללים לפי המטרה
            if ((map.Goal == "Collect" || map.Goal == "Escape" || map.Goal == "Protect") && bananas == 0)
                return "Put at least one banana.";
            if ((map.Goal == "DeepFreeze" || map.Goal == "Survive") && monsters == 0)
                return "Put at least one monster.";
            if (map.Goal == "Escape" && exits != 1)
                return "An Escape map needs exactly one exit.";
            if (map.Goal != "Escape" && exits > 0)
                return "The exit is only for Escape maps.";
            if (map.Goal == "Protect" && cones != 1)
                return "A Protect map needs exactly one cone.";
            if (map.Goal != "Protect" && cones > 0)
                return "The cone is only for Protect maps.";
            if (map.Goal == "Yeti" && yetis != 1)
                return "A Yeti map needs exactly one Yeti.";
            if (map.Goal != "Yeti" && yetis > 0)
                return "The Yeti is only for Yeti maps.";

            //BFS: מתחילים מהשחקן ומתפשטים לכל משבצת שאפשר להגיע אליה.
            //קיר וינשוף חוסמים. קרח אפשר לשבור ועל מים אפשר לבנות גשר, אז הם לא חוסמים
            bool[,] reached = new bool[Rows, Cols];
            Queue<int[]> queue = new Queue<int[]>();
            reached[playerRow, playerCol] = true;
            queue.Enqueue(new int[] { playerRow, playerCol });
            int[] rowStep = { -1, 1, 0, 0 }; //למעלה, למטה, שמאלה, ימינה
            int[] colStep = { 0, 0, -1, 1 };
            while (queue.Count > 0)
            {
                int[] square = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int row = square[0] + rowStep[i];
                    int col = square[1] + colStep[i];
                    if (row < 0 || row >= Rows || col < 0 || col >= Cols)
                        continue; //מחוץ ללוח
                    if (reached[row, col] || rows[row][col] == '#' || rows[row][col] == 'O')
                        continue; //כבר הגענו לשם, או שזה קיר או ינשוף
                    reached[row, col] = true;
                    queue.Enqueue(new int[] { row, col });
                }
            }

            //כל פרי, פתית שלג, יציאה וגביע חייבים להיות במקום שאפשר להגיע אליו
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Cols; col++)
                {
                    if ("FGSEK".IndexOf(rows[row][col]) >= 0 && !reached[row, col])
                        return "Every fruit, snowflake, exit and cone must be reachable from the player.";
                }
            }

            return ""; //המפה תקינה
        }
    }
}
