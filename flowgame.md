# זרימת מידע: BrainFreeze, מסד נתונים בשרת וטבלת שיאים

## הרעיון

BrainFreeze הוא משחק הרפתקאות של 12 שלבים. כל שחקן משחק לבד, בקצב שלו: הוא אוסף פירות, מקפיא מפלצות, שומר על חיים ומשלים את מטרת השלב. השרת אינו מזיז את הדמויות ואינו מנהל לוח משחק משותף.

השרת מחזיק את **מסד הנתונים**: המשתמשים, ההתקדמות (כמה שלבים פתוחים), המטבעות, והזמן הכי טוב של כל שחקן בכל שלב שניצח. כך כל המחשבים שמתחברים לאותו שרת רואים את אותם משתמשים ואת אותה **טבלת שיאים**.

טבלת השיאים מדרגת לפי ההישג במשחק כולו: קודם מי שעבר הכי הרבה שלבים, ובשוויון מי שהזמן הכולל שלו (סכום הזמנים הכי טובים שלו בכל שלב) הכי קצר. שחקן שסיים את כל 12 השלבים מהר יותר נמצא למעלה.

## רקע: ארכיטקטורת שרת־לקוח (Client-Server)

בארכיטקטורת שרת־לקוח יש תוכנה מרכזית אחת, **השרת**, והרבה תוכנות שמתחברות אליה, **הלקוחות**.

- **השרת** רץ כל הזמן ומחכה לחיבורים. הוא מקשיב בכתובת IP ובפורט מסוימים, מקבל בקשות, מטפל בהן ושולח תשובה. אצלנו זה `GameServer`, בפורט 9000.
- **הלקוח** הוא התוכנה שהמשתמש מפעיל. הוא יוזם את החיבור לשרת (לכן הוא צריך לדעת את ה־IP והפורט של השרת), שולח בקשות ומציג את התשובות. אצלנו זה המשחק `BrainFreeze`, וכל מחשב שמריץ אותו הוא לקוח.

**כתובת IP ופורט.** כתובת ה־IP מזהה מחשב ברשת (למשל `192.168.1.20`, או `127.0.0.1` כשהשרת רץ על אותו מחשב), והפורט מזהה תוכנה בתוך המחשב. כשהשרת מתחיל הוא מדפיס את הכתובות שלו (`GameServer/Program.cs`), והשחקן מקליד אחת מהן בחלון החיבור.

**TCP.** המשחק והשרת מחוברים בחיבור TCP: חיבור קבוע שנשאר פתוח, ושכל מה שנשלח בו מגיע בשלמות ובאותו סדר. משתמשים בספרייה **WatsonTcp**: השרת יורש מ־`WatsonTcpServer` והלקוח מ־`WatsonTcpClient`. הספרייה דואגת שכל הודעה תגיע כיחידה אחת, ומאפשרת לצרף לה Metadata.

**בקשה ותשובה.** הלקוח שולח פקודה (למשל `Login`), והשרת עונה בפקודה משלו (`LoginOk` או `LoginFailed`). השרת מזהה כל לקוח לפי ה־`Guid` של החיבור שלו, ולכן התשובה חוזרת רק ללקוח ששאל.

**כמה לקוחות בו זמנית.** השרת מקבל הודעות מכמה לקוחות במקביל, ולכן הוא מטפל בהודעה אחת בכל פעם (`lock`), כדי ששני לקוחות לא ישנו את רשימת המחוברים באותו רגע. במשחק, ההודעות מגיעות ב־thread של הרשת, ו־`Client.cs` מעביר אותן ל־thread של המסך (`Dispatcher`), כי רק בו מותר לשנות את הדפים.

**למה מסד הנתונים בשרת:**

- **מקום אחד לכל המידע.** כל השחקנים רואים את אותם נתונים, ואפשר להמשיך לשחק מכל מחשב.
- **אבטחה.** את המשחק השחקן מריץ אצלו ויכול לשנות, ולכן השרת לא סומך עליו: הוא בודק כל בקשה בעצמו (סיסמה, מטבעות, זמן השלב) לפני שהוא שומר.
- **החיסרון:** בלי שרת אי אפשר לשחק. אם החיבור נקטע, המשחק חוזר לתפריט ומבקש להתחבר מחדש.

**הרשאה ברשת.** אפליקציית UWP צריכה הרשאה כדי להתחבר למחשב אחר ברשת המקומית, ולכן ב־`Package.appxmanifest` יש `privateNetworkClientServer`.

## הפרויקטים

| פרויקט | סוג | תפקיד |
|---|---|---|
| `BrainFreeze` | UWP | המשחק (הלקוח). `Client.cs` יורש מ־`WatsonTcpClient`. |
| `GameServer` | .NET 8, Console | השרת. `Server.cs` יורש מ־`WatsonTcpServer` ומחזיק את מסד הנתונים. |
| `DBProject` | .NET Standard 2.0 | משותף ללקוח ולשרת: המחלקות ב־`DBProject.Models`, רשימת המוצרים `Products`, הבודק `MapChecker` (המשחק והשרת), והמחלקה `DataBase` (SQLite, רק השרת משתמש בה). |
| `GameEngine` | UWP Class Library | המנוע של המורה. |

כל הודעה היא **פקודה** שנשלחת ב־`Metadata["Command"]` ו**מידע** (טקסט, בדרך כלל JSON של מחלקה מ־`DBProject.Models`).

## מה משותף לכל הלקוחות

**קוד משותף: הספרייה `DBProject`.** גם המשחק (`BrainFreeze.csproj`) וגם השרת (`GameServer.csproj`) מפנים אליה (`ProjectReference`), ולכן שני הצדדים משתמשים באותן מחלקות בדיוק:

- **המחלקות ב־`DBProject.Models`** (`User`, `GameData`, `StageFinished`, `HighScore`, `Map`, `Product`, `ShopState`). צד אחד הופך אובייקט ל־JSON (`JsonSerializer.Serialize`), והצד השני מחזיר אותו לאובייקט מאותה מחלקה (`JsonSerializer.Deserialize`). כיוון שזו אותה מחלקה, שני הצדדים מסכימים על המבנה של כל הודעה.
- **`Products.All`**: רשימת המוצרים והמחירים. החנות במשחק בונה ממנה את הכרטיסים, והשרת ממלא ממנה את הטבלה Product ובודק לפיה כל קנייה.
- **בדיקות משותפות**: `User.IsValidMail` (האימייל בהרשמה) ו־`MapChecker` (מפה מבונה השלבים). המשחק בודק כדי להציג שגיאה מיד, והשרת בודק שוב עם אותו קוד, כי אסור לסמוך על הלקוח.
- המחלקה `DataBase` נמצאת באותה ספרייה, אבל **רק השרת** קורא לה.

**מידע משותף: מסד הנתונים האחד בשרת.** כל המחשבים שמתחברים לאותו שרת רואים את אותם משתמשים, את אותה טבלת שיאים ואת אותן מפות קהילה. אפשר להתחבר עם אותו משתמש ממחשב אחר ולהמשיך מאותו מקום (שלבים פתוחים, מטבעות, קניות). גם רשימת המחוברים (`players` בשרת) משותפת, ובעזרתה השרת מונע מאותו משתמש להתחבר משני מחשבים באותו זמן.

**מה לא משותף:** כל שחקן מריץ את השלב אצלו (הלוח, המפלצות, הניקוד), והשרת לא מסנכרן אותו עם אחרים. השרת גם לא שולח הודעה לכל הלקוחות ביחד: `Send(player, ...)` תמיד עונה רק ללקוח ששאל. שחקן רואה מידע של שחקנים אחרים רק כשהוא מבקש אותו (`GetLeaderboard`, `GetMaps`).

## מסד הנתונים (בשרת)

### איפה הוא נמצא

מסד הנתונים נמצא **בשרת**, לא אצל השחקנים. זה קובץ SQLite אחד בשם `BrainFreeze.db`, ליד קובץ ההרצה של השרת (כשמריצים מ־Visual Studio: `GameServer\bin\Debug\net8.0\BrainFreeze.db`). את המקום קובעת השורה הזאת ב־`DBProject/DataBase.cs`:

```csharp
static string path = Path.Combine(AppContext.BaseDirectory, "BrainFreeze.db"); //הקובץ נמצא ליד קובץ ההרצה של השרת
```

כשהשרת מתחיל הוא קורא ל־`DataBase.CreateTables()`, שיוצרת את הקובץ ואת הטבלאות אם הם עוד לא קיימים. במשחק עצמו (הלקוח) אין קובץ של מסד נתונים, והוא אף פעם לא קורא ל־`DataBase`: כל המידע עובר דרך השרת.

### איך רואים אותו

פותחים את התוכנה **DB Browser for SQLite**, לוחצים Open Database (או Open Database Read Only, כדי לא לשנות בטעות) ובוחרים את הקובץ `BrainFreeze.db` שבתיקייה של השרת.

- בלשונית **Database Structure** רואים את 6 הטבלאות ואת העמודות של כל אחת.
- בלשונית **Browse Data** בוחרים טבלה ורואים את השורות שלה, למשל את המשתמשים שנרשמו.
- בלשונית **Execute SQL** אפשר להריץ שאילתה, למשל `SELECT * FROM User`.

אם משנים משהו ב־DB Browser צריך ללחוץ Write Changes. עד אז הקובץ נעול, והשרת לא יכול לשמור בו.

### הטבלאות

| טבלה | מטרה | שדות | מתי משתנה |
|---|---|---|---|
| `User` | המשתמשים: מי יכול להתחבר למשחק | UserId (PK), UserName (ייחודי, UNIQUE), UserPassword, UserMail | בהרשמה ובשינוי סיסמה |
| `GameData` | ההתקדמות של כל משתמש: כמה שלבים פתוחים לו, כמה מטבעות יש לו, ובאיזו דמות ורקע הוא משחק | UserId (PK, FK), MaxLevel, Money, CurrentCharacterId (FK), CurrentBackgroundId (FK) | בסוף כל שלב, ובקנייה או בחירה בחנות |
| `UserLevel` | הזמן הכי טוב של כל משתמש בכל שלב שניצח. ממנה בונים את טבלת השיאים | UserId (PK, FK), LevelNumber (PK), BestTime (בשניות) | כשהשחקן מנצח בשלב מהר יותר מהזמן הכי טוב שלו |
| `Maps` | המפות שהמשתמשים בנו בבונה השלבים, כדי שכולם יוכלו לשחק בהן | MapId (PK), UserId (FK), MapName, Goal, MapText (12 שורות של 18 אותיות) | כשמשתמש שומר או מוחק מפה בבונה השלבים |
| `Product` | המוצרים בחנות (טעמים של גלידה ורקעים) והמחיר של כל אחד | ProductId (PK), ProductName, ProductPrice | לא משתנה: השרת ממלא אותה מהרשימה `Products.All` (DBProject) |
| `UserProduct` | מה כל משתמש קנה בחנות. זו טבלה מקשרת בין User ל־Product | UserId (PK, FK), ProductId (PK, FK) | בקנייה בחנות |

### הקשרים בין הטבלאות

התרשים נמצא בקובץ `DatabaseDiagram.drawio` (פותחים אותו ב־draw.io או באתר app.diagrams.net). כל קו בתרשים יוצא מעמודת FK ומגיע ל־PK שהיא מצביעה עליו.

| קשר | סוג | דרך העמודה | מה זה אומר |
|---|---|---|---|
| User — GameData | אחד לאחד | `GameData.UserId` | לכל משתמש יש בדיוק שורה אחת של נתוני משחק. היא נוצרת יחד עם המשתמש בהרשמה (`AddUser`). |
| User — UserLevel | אחד להרבה | `UserLevel.UserId` | משתמש יכול לנצח בהרבה שלבים, ולכל שלב שניצח יש לו שורה אחת. |
| User — Maps | אחד להרבה | `Maps.UserId` | משתמש יכול לבנות הרבה מפות, ולכל מפה יש בונה אחד. |
| User — Product | הרבה להרבה, דרך `UserProduct` | `UserProduct.UserId`, `UserProduct.ProductId` | משתמש יכול לקנות הרבה מוצרים, ואת אותו מוצר יכולים לקנות הרבה משתמשים. כל קנייה היא שורה ב־UserProduct. |
| Product — GameData | אחד להרבה (פעמיים) | `GameData.CurrentCharacterId`, `GameData.CurrentBackgroundId` | הדמות והרקע שהשחקן בחר הם מוצרים מהטבלה Product. הרבה שחקנים יכולים לבחור באותו מוצר. |

### מפתחות: PK ו־FK

**PK (Primary Key, מפתח ראשי)** הוא עמודה, או כמה עמודות ביחד, שמזהה כל שורה בטבלה. אין שתי שורות עם אותו PK, והוא לא יכול להיות ריק. בעזרתו מגיעים לשורה אחת בדיוק, למשל `WHERE UserId = 5`.

- ב־`User` וב־`Maps` ה־PK הוא `AUTOINCREMENT`: SQLite נותן לכל שורה חדשה את המספר הבא, ולכן בהרשמה לא שולחים מספר.
- ב־`Product` המספרים קבועים ומגיעים מהרשימה `Products.All` (למשל Chocolate = 2), כי גם המשחק וגם השרת צריכים לדעת אותם מראש.
- ב־`UserLevel` ה־PK הוא **שתי עמודות ביחד**, `(UserId, LevelNumber)`. כך לכל משתמש יש לכל היותר שורה אחת בכל שלב, ו־`SaveBestTime` רק מעדכן אותה (`INSERT OR IGNORE` ואחריו `UPDATE`).
- ב־`UserProduct` ה־PK הוא `(UserId, ProductId)`, ולכן אי אפשר לקנות את אותו מוצר פעמיים (`INSERT OR IGNORE`).
- ב־`GameData` ה־PK הוא `UserId`, והוא גם FK. כך לכל משתמש יש בדיוק שורה אחת: זה הקשר "אחד לאחד".

**FK (Foreign Key, מפתח זר)** הוא עמודה ששומרת ערך של PK מטבלה אחרת, וכך מקשרת שורה לשורה. למשל `Maps.UserId = 5` אומר שהמפה שייכת למשתמש שה־UserId שלו 5. ב־`CreateTables` כותבים את זה עם `REFERENCES`:

```csharp
"UserId INTEGER NOT NULL REFERENCES User(UserId), " +
```

בעזרת FK מחברים טבלאות בשאילתה עם `JOIN`. למשל טבלת השיאים (`GetHighScores`) מחברת את `UserLevel` ל־`User`, כדי להציג את שם המשתמש ליד הזמן:

```sql
FROM User JOIN UserLevel ON User.UserId = UserLevel.UserId
```

חשוב לדעת: SQLite בודק ש־FK באמת מצביע על שורה קיימת רק אם מפעילים את הבדיקה עם `PRAGMA foreign_keys = ON` בכל חיבור, ו־`DataBase.Open()` לא מפעיל אותה. במקום זה השרת שומר רק מספרים שהוא בטוח בהם: ה־UserId הוא תמיד של המשתמש המחובר בחיבור הזה, וה־ProductId הוא תמיד מוצר מהרשימה `Products.All`.

## תרשים ההודעות

```mermaid
sequenceDiagram
    participant C as המשחק (לקוח)
    participant S as השרת
    participant D as מסד הנתונים
    C->>S: התחברות לשרת (IP)
    C->>S: Login — שם וסיסמה
    S->>D: בדיקת המשתמש
    S-->>C: LoginOk — המשתמש ונתוני המשחק שלו
    C->>S: StageStarted — מספר השלב
    S->>S: השרת זוכר את השלב ומתחיל למדוד זמן
    Note over C: השחקן משחק את השלב אצלו
    C->>S: StageFinished — ניצחון/הפסד וניקוד
    S->>S: השרת מחשב כמה זמן עבר ובודק את התוצאה
    S->>D: מטבעות, שלב פתוח, וזמן הכי טוב (אחרי ניצחון)
    S-->>C: GameDataUpdated — מטבעות ושלבים פתוחים
    C->>S: GetLeaderboard — 0 (כל המשחק) או מספר שלב
    S->>D: 5 המובילים
    S-->>C: Leaderboard
```

## Flow: Client → Server

את הקוד של כל שלב בטבלה (בלקוח, בשרת ובמסד הנתונים) רואים בסוף הקובץ, בפרק "הקוד של כל שלב".

| שלב | לקוח | שרת |
|---|---|---|
| חיבור | חלון החיבור (`ConnectDialog`) מבקש את כתובת ה־IP של השרת, ו־`Client.Connect()` מתחבר. | מוסיף את הלקוח לרשימת `players` לפי ה־`Guid` שלו. |
| הרשמה | בודק שהשם 3 עד 12 תווים, שהאימייל בנוי נכון (למשל name@mail.com) ושהסיסמה לפחות 4 תווים ופעמיים זהה, ושולח `Register` עם User (שם, סיסמה, אימייל). | בודק שוב את אותם כללים (`User.IsValidMail` משותף למשחק ולשרת) ושהשם פנוי. את הסיסמה השנייה בודק רק המשחק, כי לשרת נשלחת סיסמה אחת. אחר כך מוסיף שורה ל־User ול־GameData (שלב 1 פתוח, 0 מטבעות), ושולח `LoginOk` או `RegisterFailed`. |
| התחברות | שולח `Login` עם שם וסיסמה. אחרי ההתחברות התפריט מציג בפינה "Welcome, שם!". | בודק במסד הנתונים ושהמשתמש לא מחובר ממחשב אחר. שולח `LoginOk` עם המשתמש ונתוני המשחק (בלי הסיסמה), או `LoginFailed`. |
| שכחתי סיסמה | שולח `ResetPassword` עם שם, אימייל וסיסמה חדשה. | מחליף את הסיסמה רק אם הסיסמה החדשה לפחות 4 תווים, השם והאימייל מתאימים, והסיסמה החדשה שונה מהקודמת, ושולח `ResetOk` או `ResetFailed`. |
| בחירת שלב | דף בחירת השלב מציג את השלבים הפתוחים לפי `MaxLevel`. | — |
| תחילת שלב | שולח `StageStarted` עם מספר השלב (גם ב־Retry וב־Next). | אם השלב פתוח לשחקן, זוכר אותו ואת שעת ההתחלה לפי שעון השרת. |
| משחק | מריץ מקומית את השלב. החצים או WASD מזיזים את הגלידה, רווח בונה או שובר קרח. | אינו מסנכרן תנועות או מפלצות. |
| סוף שלב | שולח פעם אחת `StageFinished` עם ניצחון או הפסד והניקוד. | מודד בעצמו כמה זמן עבר, בודק את התוצאה, מוסיף מטבעות (ניקוד ÷ 10), ואחרי ניצחון שומר את הזמן אם הוא שיא אישי ופותח את השלב הבא. שולח `GameDataUpdated`. |
| טבלת שיאים | דף טבלת השיאים שולח `GetLeaderboard` עם `0` (כל המשחק) או עם מספר שלב (`1` עד `12`), לפי הכפתור שנלחץ. | שולח `Leaderboard` עם 5 המובילים: בכל המשחק לפי מספר השלבים ואז הזמן הכולל, ובשלב אחד לפי הזמן הכי טוב בו. |
| התנתקות | הקישור "Log out" בתפריט שולח `Logout` ומוחק את המשתמש מהמשחק. | שוכח את המשתמש בחיבור הזה (כך אפשר להתחבר איתו שוב, גם ממחשב אחר). |
| רשימת המפות | דף המפות (כפתור Maps בתפריט) שולח `GetMaps`. | שולח `Maps` עם כל המפות שהמשתמשים בנו, החדשה ראשונה, עם שם הבונה. |
| בניית מפה | בונה השלבים: בוחרים משבצת מהלוח הצדדי ולוחצים על הלוח. בשמירה `MapChecker` בודק את המפה, ואז נשלח `SaveMap` עם Map (שם, מטרה, המפה). | בודק שוב עם `MapChecker`, ומפה קיימת רק מי שבנה אותה יכול לשנות. שומר בטבלה Maps ושולח `MapSaved` או `MapFailed`. |
| מחיקת מפה | שולח `DeleteMap` עם מספר המפה (רק ליד מפות של המשתמש). | מוחק רק אם השולח בנה את המפה, ושולח `Maps` עם הרשימה החדשה, או `MapFailed`. |
| משחק במפה | `Play` ליד מפה פותח את דף המשחק עם המפה: אותו `LoadMap` של השלבים. | לא מקבל `StageStarted`/`StageFinished`: מפות של משתמשים לא נכנסות לטבלת השיאים. |
| חנות | דף החנות שולח `GetShop`, ומציג לכל מוצר "Buy N", "Use" או "In use". הקנייה שולחת `BuyProduct` והבחירה `SelectProduct` עם מספר המוצר. | בודק בעצמו שיש מספיק מטבעות, שהמוצר לא נקנה כבר, ושבוחרים רק מוצר שנקנה או חינמי. שומר ב־UserProduct וב־GameData ושולח `Shop` (מה נקנה, המטבעות והבחירות) או `BuyFailed`. |
| השפעת החנות במשחק | הדמות: Chocolate מהירה יותר, Strawberry עם 4 חיים, ותמונה של חבר משנה רק את המראה. הרקע: Night חשוך עם אור סביב השחקן, Candy נמשך דקה ופרי שווה 20. | לפי הרקע שבמסד הנתונים: ב־Night המטבעות כפולים, וב־Candy השלב נמדד עד 60 שניות וניצחון ב־Survive מתקבל אחרי דקה. |
| ניתוק וחיבור מחדש | המשחק חוזר לתפריט ומציג שוב את חלון החיבור. אחרי החיבור שולח `ResumeSession` עם השם והסיסמה ששמורים במשחק. | `ResumeSession` מחבר אותו מחדש כמו `Login`. |

## הודעות לדוגמה

`StageFinished` (מהמשחק לשרת):

```json
{ "StageNumber": 3, "Won": true, "Score": 180 }
```

`GameDataUpdated` (מהשרת למשחק):

```json
{ "UserId": 1, "MaxLevel": 4, "Money": 120 }
```

`Leaderboard` (מהשרת למשחק):

```json
[
  { "UserName": "IceFox", "StagesCleared": 12, "TotalSeconds": 845 },
  { "UserName": "MintCone", "StagesCleared": 12, "TotalSeconds": 910 },
  { "UserName": "Dana", "StagesCleared": 7, "TotalSeconds": 402 }
]
```

## מה בודק השרת

- פקודות של משחק (`StageStarted`, `StageFinished`) מתקבלות רק משחקן מחובר, והשרת יודע מי שלח כל הודעה לפי החיבור, ולכן אי אפשר לשנות נתונים של משתמש אחר.
- **את הזמן מודד השרת**, מ־`StageStarted` עד `StageFinished`, ולכן אי אפשר לשלוח זמן מהיר מזויף.
- תוצאה נשמרת רק לשלב שהשחקן התחיל ושפתוח לו, ורק פעם אחת לכל התחלה. תוצאה שלא עוברת את הבדיקות לא נשמרת, והשרת לא עונה עליה.
- ניקוד חייב להיות בין 0 ל־3000. ניצחון בשלב `Survive` (3-2) נחשב רק כשהזמן כמעט נגמר: לפחות 115 שניות לפי שעון השרת (5 שניות מרווח לעיכוב ברשת), וברקע Candy לפחות 55 שניות.
- אימייל בהרשמה חייב להיות בנוי נכון, וסיסמה חדשה בשכחתי סיסמה חייבת להיות שונה מהקודמת.
- מפה נשמרת רק אם `MapChecker` מאשר אותה: שחקן אחד בדיוק, פירות ומטרה מתאימים (יציאה רק ב־Escape, גביע רק ב־Protect, יטי רק ב־Yeti), וכל פרי, פתית שלג, יציאה וגביע במקום שאפשר להגיע אליו (BFS משחקן; קיר וינשוף חוסמים). את הבונה של מפה השרת קובע לפי החיבור, ורק הוא יכול לשנות או למחוק אותה.
- בחנות השרת בודק את המטבעות ואת הבעלות בעצמו, והחוקים של Night ו־Candy נקבעים לפי הרקע שבמסד הנתונים ולא לפי מה שהמשחק שולח.
- הודעה שבורה לא מפילה את השרת.

השרת אינו יכול לבדוק שהשלב באמת שוחק כך, כי המשחק רץ במחשב של השחקן; הבדיקות מונעות תוצאות בלתי אפשריות. הסיסמאות נשמרות ונשלחות כטקסט רגיל, כמו בדוגמה של המורה.

## התאמה למבנה המשחק

- `Classes/GameManager.cs` מנהל ניקוד, זמן (120 שניות), חיים (3), ניצחון וסוף שלב. הוא מחזיק גם את `GameManager.User` (השחקן המחובר) ואת `GameManager.Client` (החיבור לשרת).
- `Pages/GamePage.xaml.cs` שולח `StageStarted` כשהשלב מתחיל ו־`StageFinished` באירוע `OnGameOver`, ומעדכן את נתוני השחקן כשמגיע `GameDataUpdated`.
- `Classes/Stages.cs` מגדיר 12 שלבים ומטרות כגון `Collect`, `DeepFreeze`, `Escape`, `Survive`, `Protect` ו־`Yeti`. לשרת נשלח רק מספר השלב (1 עד 12), לא מצב הלוח.
- `DBProject/DataBase.cs` (SQLite, הקובץ `BrainFreeze.db` ליד השרת): `SaveBestTime` שומר את הזמן הכי טוב לכל משתמש ולכל שלב, ו־`GetHighScores` מחזיר את 5 המובילים לפי מספר השלבים ואז לפי הזמן הכולל, ו־`GetStageHighScores` את 5 הזמנים הכי טובים בשלב אחד.

## הקוד של כל שלב

בכל שלב מוצג הקוד בצד הלקוח, בצד השרת ובמסד הנתונים, לפי הסדר שבו ההודעה עוברת.

### חיבור

**לקוח — שליחה** (`Pages/ConnectDialog.xaml.cs`, `ConnectButton_Click`):

```csharp
string ip = ServerIpInput.Text.Trim();
ErrorText.Text = "Connecting...";

try
{
    Client client = new Client(ip, Client.Port);
    await Task.Run(() => client.Connect()); //מתחברים ברקע, כדי שהמסך לא ייתקע

    GameManager.Client = client;
    client.Disconnected += ServerLost;
    ApplicationData.Current.LocalSettings.Values["ServerIp"] = ip;
```

**שרת** (`GameServer/Server.cs`, `ClientConnected`):

```csharp
private void ClientConnected(object sender, ConnectionEventArgs e)
{
    lock (locker)
    {
        Player player = new Player();
        player.Guid = e.Client.Guid;
        player.IpPort = e.Client.IpPort;
        players.Add(player);
        Console.WriteLine(e.Client.IpPort + " connected");
    }
}
```

אין חלק במסד הנתונים: החיבור לא נוגע בו.

### הרשמה

**לקוח — שליחה** (`Pages/Register.xaml.cs`, `RegisterButton_Click`):

```csharp
if (userName.Length < 3 || userName.Length > 12)
    ErrorText.Text = "The username must be 3 to 12 characters.";
else if (!User.IsValidMail(mail))
    ErrorText.Text = "Please enter a real email, like name@mail.com.";
else if (password.Length < 4)
    ErrorText.Text = "The password must be at least 4 characters.";
else if (password != ConfirmPasswordInput.Password)
    ErrorText.Text = "The two passwords are not the same.";
else
{
    // ...
    GameManager.Client.Send("Register", JsonSerializer.Serialize(user));
}
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `Register`):

```csharp
if (command == "Register")
    Register(player, data);
// ...
User user = JsonSerializer.Deserialize<User>(data);

string error = "";
if (user.UserName == null || user.UserName.Length < 3 || user.UserName.Length > 12)
    error = "The username must be 3 to 12 characters.";
else if (!User.IsValidMail(user.UserMail))
    error = "Please enter a real email, like name@mail.com.";
else if (user.UserPassword == null || user.UserPassword.Length < 4)
    error = "The password must be at least 4 characters.";
else if (DataBase.UserExists(user.UserName))
    error = "This username is taken. Please choose another one.";
```

**שרת — התשובה** (`GameServer/Server.cs`, `Register`):

```csharp
if (error != "")
{
    Send(player, "RegisterFailed", error);
    return;
}

DataBase.AddUser(user.UserName, user.UserPassword, user.UserMail);
LogIn(player, DataBase.Login(user.UserName, user.UserPassword)); //המשתמש החדש מחובר מיד
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `UserExists`):

```csharp
command.CommandText = "SELECT COUNT(*) FROM User WHERE UserName = @name";
command.Parameters.AddWithValue("@name", userName);
long count = (long)command.ExecuteScalar(); //כמה משתמשים נמצאו
return count > 0;
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `AddUser`):

```csharp
//last_insert_rowid() הוא המספר ש-SQLite נתן עכשיו למשתמש החדש
command.CommandText =
    "INSERT INTO User (UserName, UserPassword, UserMail) VALUES (@name, @password, @mail);" +
    "INSERT INTO GameData (UserId, MaxLevel, Money, CurrentCharacterId, CurrentBackgroundId) VALUES (last_insert_rowid(), 1, 0, 1, 4);";
command.Parameters.AddWithValue("@name", userName);
command.Parameters.AddWithValue("@password", password);
command.Parameters.AddWithValue("@mail", mail);
command.ExecuteNonQuery();
```

**לקוח — התשובה** (`Pages/Register.xaml.cs`, `MessageArrived`):

```csharp
if (command == "LoginOk")
{
    //נרשמת ומחובר
    User user = JsonSerializer.Deserialize<User>(data);
    user.UserPassword = PasswordInput.Password; //שומרים את הסיסמה רק במשחק, כדי להתחבר מחדש אם החיבור נקטע
    GameManager.User = user;
    Frame.Navigate(typeof(MenuPage));           //מעבר לתפריט
}
else if (command == "RegisterFailed")
{
    ErrorText.Text = data; //למשל: שם המשתמש תפוס
}
```

### התחברות

**לקוח — שליחה** (`Pages/Login.xaml.cs`, `LoginButton_Click`):

```csharp
User user = new User();
user.UserName = UsernameInput.Text;
user.UserPassword = PasswordInput.Password;
GameManager.Client.Send("Login", JsonSerializer.Serialize(user));
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `Login`):

```csharp
else if (command == "Login" || command == "ResumeSession")
    Login(player, data); //חיבור מחדש אחרי ניתוק = התחברות עם השם והסיסמה ששמורים במשחק
// ...
User typed = JsonSerializer.Deserialize<User>(data); //מה שהשחקן הקליד
User user = null;
if (typed.UserName != null && typed.UserPassword != null)
    user = DataBase.Login(typed.UserName, typed.UserPassword);

if (user == null)
    Send(player, "LoginFailed", "Wrong username or password.");
else if (players.Any(p => p != player && p.User != null && p.User.UserId == user.UserId))
    Send(player, "LoginFailed", "This user is already playing on another computer.");
else
    LogIn(player, user);
```

**שרת — התשובה** (`GameServer/Server.cs`, `LogIn`):

```csharp
user.UserPassword = ""; //לא שולחים את הסיסמה חזרה ברשת
player.User = user;
player.Stage = 0;
Send(player, "LoginOk", JsonSerializer.Serialize(user));
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `Login`):

```csharp
command.CommandText =
    "SELECT User.UserId, UserName, UserPassword, UserMail, MaxLevel, Money, CurrentCharacterId, CurrentBackgroundId " +
    "FROM User JOIN GameData ON User.UserId = GameData.UserId " +
    "WHERE UserName = @name AND UserPassword = @password";
command.Parameters.AddWithValue("@name", userName);
command.Parameters.AddWithValue("@password", password);

SqliteDataReader reader = command.ExecuteReader();
if (!reader.Read())
    return null; //אין משתמש כזה
```

**לקוח — התשובה** (`Pages/Login.xaml.cs`, `MessageArrived`):

```csharp
if (command == "LoginOk")
{
    User user = JsonSerializer.Deserialize<User>(data); //המשתמש ונתוני המשחק שלו
    user.UserPassword = PasswordInput.Password;          //שומרים את הסיסמה רק במשחק, כדי להתחבר מחדש אם החיבור נקטע
    GameManager.User = user;                            //מעכשיו המשחק יודע מי השחקן
    Frame.Navigate(typeof(MenuPage));                   //מעבר לתפריט
}
else if (command == "LoginFailed")
{
    ErrorText.Text = data; //השרת שולח מה לא בסדר
}
```

**לקוח — "Welcome"** (`Pages/MenuPage.xaml.cs`, `ShowUser`):

```csharp
if (GameManager.User != null)
{
    WelcomeText.Text = "Welcome, " + GameManager.User.UserName + "!";
    WelcomePanel.Visibility = Visibility.Visible;
    AccountBar.Visibility = Visibility.Collapsed;
}
```

### שכחתי סיסמה

**לקוח — שליחה** (`Pages/ForgotPassword.xaml.cs`, `ResetButton_Click`):

```csharp
User user = new User();
user.UserName = UsernameInput.Text;
user.UserMail = MailInput.Text;
user.UserPassword = newPassword; //הסיסמה החדשה
GameManager.Client.Send("ResetPassword", JsonSerializer.Serialize(user));
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `ResetPassword`):

```csharp
else if (command == "ResetPassword")
    ResetPassword(player, data);
// ...
oldPassword = DataBase.GetPassword(typed.UserName, typed.UserMail); //null אם השם והאימייל לא מתאימים
// ...
else if (oldPassword == null)
    Send(player, "ResetFailed", "This username and email don't match.");
else if (typed.UserPassword == oldPassword)
    Send(player, "ResetFailed", "The new password must be different from the old one.");
else
{
    DataBase.ResetPassword(typed.UserName, typed.UserMail, typed.UserPassword);
    Send(player, "ResetOk", "ok");
}
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `GetPassword`):

```csharp
command.CommandText = "SELECT UserPassword FROM User WHERE UserName = @name AND UserMail = @mail";
command.Parameters.AddWithValue("@name", userName);
command.Parameters.AddWithValue("@mail", mail);
object password = command.ExecuteScalar(); //null אם לא נמצאה שורה
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `ResetPassword`):

```csharp
command.CommandText = "UPDATE User SET UserPassword = @password WHERE UserName = @name AND UserMail = @mail";
command.Parameters.AddWithValue("@password", newPassword);
command.Parameters.AddWithValue("@name", userName);
command.Parameters.AddWithValue("@mail", mail);
int changed = command.ExecuteNonQuery(); //כמה שורות השתנו
return changed > 0;
```

**לקוח — התשובה** (`Pages/ForgotPassword.xaml.cs`, `MessageArrived`):

```csharp
if (command == "ResetOk")
    Frame.GoBack();        //הסיסמה הוחלפה: חזרה לדף ההתחברות
else if (command == "ResetFailed")
    ErrorText.Text = data; //למשל: שם המשתמש והאימייל לא מתאימים
```

### בחירת שלב

השרת לא משתתף בשלב הזה: הדף מחליט לבד לפי הנתונים שכבר קיבל בהתחברות.

**לקוח** (`Pages/StageSelect.xaml.cs`, `OnNavigatedTo`):

```csharp
foreach (Button button in StageGrid.Children)
{
    int stage = int.Parse(button.Tag.ToString()); //מספר השלב ברשימה Stages.Maps
    if (AllStagesOpen || stage < GameManager.User.GameData.MaxLevel)
    {
        button.IsEnabled = true;
        button.Opacity = 1;
    }
    else
    {
        button.IsEnabled = false;
        button.Opacity = 0.4; //שלב נעול נראה חיוור
    }
}
```

**לקוח — מעבר למשחק** (`Pages/StageSelect.xaml.cs`, `StageButton_Click`):

```csharp
Button button = (Button)sender;
int stage = int.Parse(button.Tag.ToString());
Frame.Navigate(typeof(GamePage), stage); //מעבר למשחק בשלב שנבחר
```

### תחילת שלב

**לקוח — שליחה** (`Pages/GamePage.xaml.cs`, `StartStage`):

```csharp
manager.Start();
if (customMap == null) //מפה של שחקן לא נכנסת לטבלת השיאים
    GameManager.Client.Send("StageStarted", (stage + 1).ToString()); //השרת מתחיל למדוד את הזמן (בשרת השלבים מ-1 עד 12)
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `StartStage`):

```csharp
else if (command == "StageStarted")
    StartStage(player, data);
// ...
int stage = int.Parse(data);
if (stage < 1 || stage > player.User.GameData.MaxLevel)
{
    player.Stage = 0; //שלב שעוד לא נפתח לשחקן לא נשמר
    return;
}
player.Stage = stage;
player.StageStart = DateTime.UtcNow;
```

אין חלק במסד הנתונים ואין תשובה: השרת רק זוכר בזיכרון (`Player.Stage`, `Player.StageStart`).

### משחק

השרת לא משתתף בשלב הזה: המשחק רץ כולו אצל השחקן.

**לקוח — המקשים** (`Classes/Player.cs`, `KeyToDirection`):

```csharp
if (key == VirtualKey.Up || key == VirtualKey.W)
    return "Up";
if (key == VirtualKey.Down || key == VirtualKey.S)
    return "Down";
if (key == VirtualKey.Left || key == VirtualKey.A)
    return "Left";
if (key == VirtualKey.Right || key == VirtualKey.D)
    return "Right";
return "";
```

**לקוח — רווח** (`Classes/Player.cs`, `KeyDown`):

```csharp
//רווח: בונים או שוברים קו קרח מול השחקן (רק כשהוא עומד, ופעם אחת לכל לחיצה)
if (key == VirtualKey.Space)
{
    if (!spaceDown && IsStanding() && Manager.GameState == GameState.Started)
        board.PressSpace(board.RowOf(this), board.ColOf(this), Direction);
    spaceDown = true;
}
```

### סוף שלב

**לקוח — שליחה** (`Pages/GamePage.xaml.cs`, `SendResult`):

```csharp
StageFinished result = new StageFinished();
result.StageNumber = stage + 1; //בשרת השלבים מ-1 עד 12
result.Won = manager.Won;
result.Score = manager.Score;
GameManager.Client.Send("StageFinished", JsonSerializer.Serialize(result));
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `FinishStage`):

```csharp
else if (command == "StageFinished")
    FinishStage(player, data);
// ...
StageFinished result = JsonSerializer.Deserialize<StageFinished>(data);
if (player.Stage == 0 || result.StageNumber != player.Stage)
    return; //זה לא השלב שהשחקן התחיל, או שהתוצאה שלו כבר נשמרה
if (result.Score < 0 || result.Score > MaxScore)
    return; //ניקוד לא אפשרי
player.Stage = 0; //תוצאה אחת לכל התחלה של שלב
```

**שרת — הזמן והניצחון** (`GameServer/Server.cs`, `FinishStage`):

```csharp
//השרת מודד את הזמן בעצמו: מההודעה StageStarted עד עכשיו
int seconds = (int)Math.Round((DateTime.UtcNow - player.StageStart).TotalSeconds);
if (seconds < 1)
    seconds = 1;
if (seconds > stageSeconds)
    seconds = stageSeconds; //שלב לא נמשך יותר מהזמן שלו (עיכוב ברשת לא נחשב)

bool won = result.Won;
if (won && result.StageNumber == SurviveStage && seconds < stageSeconds - 5)
    won = false; //ניצחון בשלב Survive אפשרי רק כשהזמן נגמר
```

**שרת — מטבעות, שמירה ותשובה** (`GameServer/Server.cs`, `FinishStage`):

```csharp
int coins = result.Score / 10; //מטבע על כל 10 נקודות, גם אחרי הפסד
// ...
gameData.Money += coins;
if (won)
{
    DataBase.SaveBestTime(player.User.UserId, result.StageNumber, seconds);
    if (result.StageNumber == gameData.MaxLevel && gameData.MaxLevel < StagesCount)
        gameData.MaxLevel++; //ניצחון בשלב האחרון שפתוח לשחקן פותח את הבא
}
DataBase.SaveGameData(gameData);

Send(player, "GameDataUpdated", JsonSerializer.Serialize(gameData));
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `SaveBestTime`):

```csharp
//קודם יוצרים לשלב שורה עם הזמן הזה (אם עוד אין לו שורה), ואז מעדכנים אם הזמן החדש קצר יותר
command.CommandText =
    "INSERT OR IGNORE INTO UserLevel (UserId, LevelNumber, BestTime) VALUES (@id, @level, @seconds);" +
    "UPDATE UserLevel SET BestTime = @seconds WHERE UserId = @id AND LevelNumber = @level AND BestTime > @seconds;";
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `SaveGameData`):

```csharp
command.CommandText = "UPDATE GameData SET MaxLevel = @maxLevel, Money = @money, CurrentCharacterId = @character, CurrentBackgroundId = @background WHERE UserId = @id";
```

**לקוח — התשובה** (`Pages/GamePage.xaml.cs`, `MessageArrived`):

```csharp
if (command == "GameDataUpdated")
    GameManager.User.GameData = JsonSerializer.Deserialize<GameData>(data);
```

### טבלת שיאים

**לקוח — שליחה** (`Pages/Leaderboard.xaml.cs`, `OnNavigatedTo` ו־`BoardButton_Click`):

```csharp
GameManager.Client.Send("GetLeaderboard", "0");      //בהתחלה: הטבלה של המשחק כולו
// ...
stage = int.Parse(button.Tag.ToString());
// ...
GameManager.Client.Send("GetLeaderboard", stage.ToString());
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `SendLeaderboard`):

```csharp
else if (command == "GetLeaderboard")
    SendLeaderboard(player, data);
// ...
int stage = int.Parse(data);
List<HighScore> highScores;
if (stage >= 1 && stage <= StagesCount)
    highScores = DataBase.GetStageHighScores(stage); //5 הזמנים הכי טובים בשלב
else
    highScores = DataBase.GetHighScores();           //לפי מספר השלבים ואז הזמן הכולל
Send(player, "Leaderboard", JsonSerializer.Serialize(highScores));
```

**מסד הנתונים — כל המשחק** (`DBProject/DataBase.cs`, `GetHighScores`):

```csharp
command.CommandText =
    "SELECT UserName, COUNT(*) AS StagesCleared, SUM(BestTime) AS TotalSeconds " +
    "FROM User JOIN UserLevel ON User.UserId = UserLevel.UserId " +
    "GROUP BY User.UserId " +
    "ORDER BY StagesCleared DESC, TotalSeconds ASC " +
    "LIMIT 5";
```

**מסד הנתונים — שלב אחד** (`DBProject/DataBase.cs`, `GetStageHighScores`):

```csharp
command.CommandText =
    "SELECT UserName, BestTime " +
    "FROM User JOIN UserLevel ON User.UserId = UserLevel.UserId " +
    "WHERE LevelNumber = @level " +
    "ORDER BY BestTime ASC " +
    "LIMIT 5";
command.Parameters.AddWithValue("@level", levelNumber);
```

**לקוח — התשובה** (`Pages/Leaderboard.xaml.cs`, `MessageArrived`):

```csharp
if (command != "Leaderboard")
    return;

List<HighScore> highScores = JsonSerializer.Deserialize<List<HighScore>>(data);
// ...
for (int i = 0; i < highScores.Count && i < 5; i++)
{
    int seconds = highScores[i].TotalSeconds;
    names[i].Text = highScores[i].UserName;
    if (stage == 0)
        stages[i].Text = highScores[i].StagesCleared.ToString();
    times[i].Text = seconds / 60 + ":" + (seconds % 60).ToString("00"); //למשל 12:05
}
```

### התנתקות

**לקוח — שליחה** (`Pages/MenuPage.xaml.cs`, `LogoutLink_Click`):

```csharp
GameManager.Client.Send("Logout", "");
GameManager.User = null;
ShowUser();
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `Logout`):

```csharp
else if (command == "Logout")
    Logout(player);
// ...
Console.WriteLine(player.User.UserName + " logged out");
player.User = null;
player.Stage = 0;
```

אין חלק במסד הנתונים ואין תשובה: השרת רק שוכח את המשתמש בחיבור.

### רשימת המפות

**לקוח — שליחה** (`Pages/MapsPage.xaml.cs`, `OnNavigatedTo`):

```csharp
GameManager.Client.MessageArrived += MessageArrived; //הדף מקשיב לתשובות של השרת
GameManager.Client.Send("GetMaps", "");              //מבקשים את רשימת המפות (גם כשחוזרים מבונה המפות)
```

**שרת** (`GameServer/Server.cs`, `MessageReceived`):

```csharp
else if (command == "GetMaps")
    Send(player, "Maps", JsonSerializer.Serialize(DataBase.GetMaps()));
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `GetMaps`):

```csharp
command.CommandText =
    "SELECT MapId, Maps.UserId, UserName, MapName, Goal, MapText " +
    "FROM Maps JOIN User ON Maps.UserId = User.UserId " +
    "ORDER BY MapId DESC";
```

**לקוח — התשובה** (`Pages/MapsPage.xaml.cs`, `MessageArrived`):

```csharp
if (command == "Maps")
{
    ErrorText.Text = "";
    ShowMaps(JsonSerializer.Deserialize<List<Map>>(data));
}
if (command == "MapFailed")
    ErrorText.Text = data;
```

### בניית מפה

**לקוח — שליחה** (`Pages/BuilderPage.xaml.cs`, `SaveButton_Click`):

```csharp
Map map = new Map();
map.MapId = mapId;
map.MapName = NameInput.Text;
map.Goal = (string)GoalBox.SelectedItem;
map.MapText = BuildMapText();

string error = MapChecker.Check(map);
if (error != "")
{
    ErrorText.Text = error; //מה לא בסדר במפה
    return;
}
GameManager.Client.Send("SaveMap", JsonSerializer.Serialize(map));
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `SaveMap`):

```csharp
else if (command == "SaveMap")
    SaveMap(player, data);
// ...
Map map = JsonSerializer.Deserialize<Map>(data);

string error = MapChecker.Check(map);
if (error != "")
{
    Send(player, "MapFailed", error);
    return;
}
if (map.MapId != 0 && DataBase.GetMapOwner(map.MapId) != player.User.UserId)
{
    Send(player, "MapFailed", "You can only change your own maps.");
    return;
}
```

**שרת — שמירה ותשובה** (`GameServer/Server.cs`, `SaveMap`):

```csharp
map.UserId = player.User.UserId; //הבונה הוא תמיד מי שמחובר בחיבור הזה, לא מה שהלקוח כתב
DataBase.SaveMap(map);
Send(player, "MapSaved", "ok");
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `GetMapOwner`):

```csharp
command.CommandText = "SELECT UserId FROM Maps WHERE MapId = @mapId";
command.Parameters.AddWithValue("@mapId", mapId);
object owner = command.ExecuteScalar(); //null אם לא נמצאה שורה
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `SaveMap`):

```csharp
if (map.MapId == 0)
    command.CommandText = "INSERT INTO Maps (UserId, MapName, Goal, MapText) VALUES (@userId, @name, @goal, @text)";
else
    command.CommandText = "UPDATE Maps SET MapName = @name, Goal = @goal, MapText = @text WHERE MapId = @mapId";
```

**לקוח — התשובה** (`Pages/BuilderPage.xaml.cs`, `MessageArrived`):

```csharp
if (command == "MapSaved")
    Frame.GoBack();      //חזרה לרשימת המפות
else if (command == "MapFailed")
    ErrorText.Text = data; //השרת שולח מה לא בסדר
```

### מחיקת מפה

**לקוח — שליחה** (`Pages/MapsPage.xaml.cs`, `DeleteButton_Click`):

```csharp
if (await dialog.ShowAsync() == ContentDialogResult.Primary)
    GameManager.Client.Send("DeleteMap", map.MapId.ToString());
```

**שרת** (`GameServer/Server.cs`, `MessageReceived` ואז `DeleteMap`):

```csharp
else if (command == "DeleteMap")
    DeleteMap(player, data);
// ...
int mapId = int.Parse(data);
if (DataBase.GetMapOwner(mapId) != player.User.UserId)
{
    Send(player, "MapFailed", "You can only delete your own maps.");
    return;
}
DataBase.DeleteMap(mapId);
Send(player, "Maps", JsonSerializer.Serialize(DataBase.GetMaps()));
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `DeleteMap`):

```csharp
command.CommandText = "DELETE FROM Maps WHERE MapId = @mapId";
command.Parameters.AddWithValue("@mapId", mapId);
command.ExecuteNonQuery();
```

**לקוח — התשובה** (`Pages/MapsPage.xaml.cs`, `MessageArrived`):

```csharp
if (command == "Maps")
{
    ErrorText.Text = "";
    ShowMaps(JsonSerializer.Deserialize<List<Map>>(data));
}
if (command == "MapFailed")
    ErrorText.Text = data;
```

### משחק במפה

השרת לא משתתף בשלב הזה: המשחק לא שולח `StageStarted` ולא `StageFinished` במפה של משתמש.

**לקוח — פתיחת המפה** (`Pages/MapsPage.xaml.cs`, `PlayButton_Click`):

```csharp
Map map = (Map)((Button)sender).DataContext;
Frame.Navigate(typeof(GamePage), map); //משחקים במפה
```

**לקוח — טעינת המפה** (`Pages/GamePage.xaml.cs`, `StartStage`):

```csharp
if (customMap != null)
{
    Board.Goal = customMap.Goal;
    Board.RunawayGrapes = false;
    Board.LoadMap(customMap.MapText.Split('\n')); //המפה מגיעה כטקסט אחד, שורה בכל שורת טקסט
}
else
{
    Board.Goal = Stages.Goals[stage];
    Board.RunawayGrapes = stage >= Stages.StagesPerWorld; //מעולם 2 והלאה הענבים בורחים מהשחקן
    Board.LoadMap(Stages.Maps[stage]);
}
```

**לקוח — בלי שליחה לשרת** (`Pages/GamePage.xaml.cs`, `ShowEndPanel`):

```csharp
if (customMap == null) //מפה של שחקן לא שולחת תוצאה לשרת
    SendResult();
```

### חנות

**לקוח — שליחה** (`Pages/ItemShop.xaml.cs`, `OnNavigatedTo`, `BuyButton_Click`, `UseButton_Click`):

```csharp
GameManager.Client.Send("GetShop", "");              //מבקשים מה השחקן קנה וכמה מטבעות יש לו
// ...
GameManager.Client.Send("BuyProduct", productId.ToString()); //השרת יחזיר Shop או BuyFailed
// ...
GameManager.Client.Send("SelectProduct", productId.ToString());
```

**שרת — דרך ההודעה** (`GameServer/Server.cs`, `MessageReceived`):

```csharp
else if (command == "GetShop")
    SendShop(player);
else if (command == "BuyProduct")
    BuyProduct(player, data);
else if (command == "SelectProduct")
    SelectProduct(player, data);
```

**שרת — קנייה** (`GameServer/Server.cs`, `BuyProduct`):

```csharp
if (product == null || product.ProductPrice == 0)
    Send(player, "BuyFailed", "This item can't be bought.");
else if (DataBase.GetOwnedProducts(player.User.UserId).Contains(product.ProductId))
    Send(player, "BuyFailed", "You already have " + product.ProductName + ".");
else if (gameData.Money < product.ProductPrice)
    Send(player, "BuyFailed", "Not enough coins for " + product.ProductName + ".");
else
{
    gameData.Money -= product.ProductPrice;
    DataBase.AddUserProduct(player.User.UserId, product.ProductId);
    UseProduct(gameData, product); //מה שקונים מתחילים להשתמש בו מיד
    DataBase.SaveGameData(gameData);
    SendShop(player);
}
```

**שרת — בחירה** (`GameServer/Server.cs`, `SelectProduct`):

```csharp
if (product.ProductPrice > 0 && !DataBase.GetOwnedProducts(player.User.UserId).Contains(product.ProductId))
{
    Send(player, "BuyFailed", "Buy " + product.ProductName + " first.");
    return;
}
UseProduct(player.User.GameData, product);
DataBase.SaveGameData(player.User.GameData);
SendShop(player);
```

**שרת — התשובה** (`GameServer/Server.cs`, `SendShop`):

```csharp
ShopState shop = new ShopState();
shop.Owned = DataBase.GetOwnedProducts(player.User.UserId);
shop.GameData = player.User.GameData;
Send(player, "Shop", JsonSerializer.Serialize(shop));
```

**מסד הנתונים** (`DBProject/DataBase.cs`, `GetOwnedProducts` ו־`AddUserProduct`):

```csharp
command.CommandText = "SELECT ProductId FROM UserProduct WHERE UserId = @id";
// ...
command.CommandText = "INSERT OR IGNORE INTO UserProduct (UserId, ProductId) VALUES (@userId, @productId)";
```

**לקוח — התשובה** (`Pages/ItemShop.xaml.cs`, `MessageArrived`):

```csharp
if (command == "Shop")
{
    ShopState shop = JsonSerializer.Deserialize<ShopState>(data);
    GameManager.User.GameData = shop.GameData; //המשחק ישתמש בבחירה ובמטבעות החדשים
    ErrorText.Text = "";
    ShowShop(shop);
}
if (command == "BuyFailed")
    ErrorText.Text = data;
```

**לקוח — הכפתור שמוצג** (`Pages/ItemShop.xaml.cs`, `MakeCard`):

```csharp
bool owned = product.ProductPrice == 0 || shop.Owned.Contains(product.ProductId);
if (product.ProductId == currentId)
    card.Children.Add(MakeButton("In use", false, product.ProductId, null));
else if (owned)
    card.Children.Add(MakeButton("Use", true, product.ProductId, UseButton_Click));
else
    card.Children.Add(MakeButton("Buy " + product.ProductPrice, true, product.ProductId, BuyButton_Click));
```

### השפעת החנות במשחק

**לקוח — בחירת הדמות והרקע** (`Pages/GamePage.xaml.cs`, `StartStage`):

```csharp
Board.Character = Products.Find(GameManager.User.GameData.CurrentCharacterId);
if (Board.Character == null)
    Board.Character = Products.Find(Products.Vanilla);
Board.BoardBackground = Products.Find(GameManager.User.GameData.CurrentBackgroundId);
if (Board.BoardBackground == null)
    Board.BoardBackground = Products.Find(Products.Ice);
```

**לקוח — Chocolate** (`Classes/Player.cs`, בנאי `Player`):

```csharp
if (character.ProductId == Products.Chocolate)
    speed = 1.0; //שוקולד הולך מהר יותר (מתחת ל-1.33, אחרת המנוע מפספס את המשבצת)
```

**לקוח — Strawberry ו־Candy** (`Classes/GameManager.cs`, בנאי `GameManager`):

```csharp
if (board.BoardBackground != null && board.BoardBackground.ProductId == Products.Candy)
    TimeLeft = 60;                     //ברקע Candy דקה אחת לשלב
if (board.Character != null && board.Character.ProductId == Products.Strawberry)
    Lives = 4;                         //תות: כדור שני, חיים נוסף
```

**לקוח — Night** (`Classes/GameBoard.cs`, `LoadMap`):

```csharp
//ברקע Night מוסיפים חושך מעל הכול
if (BoardBackground != null && BoardBackground.ProductId == Products.Night)
{
    darkness = new Darkness(this);
    AddObject(darkness);
    darkness.Follow(Player);
}
```

**לקוח — פרי ב־Candy** (`Classes/GameBoard.cs`, `FruitPoints`):

```csharp
//כמה נקודות פרי שווה: ברקע Candy 20, ובשאר הרקעים 10
if (BoardBackground != null && BoardBackground.ProductId == Products.Candy)
    return 20;
return 10;
```

**שרת — הרקע נקרא ממסד הנתונים** (`GameServer/Server.cs`, `FinishStage`):

```csharp
//הרקע שהשחקן בחר משנה את החוקים, והשרת יודע אותו ממסד הנתונים (לא מההודעה)
GameData gameData = player.User.GameData;
int stageSeconds = StageSeconds;
if (gameData.CurrentBackgroundId == Products.Candy)
    stageSeconds = 60; //ברקע Candy שלב נמשך דקה אחת
// ...
if (gameData.CurrentBackgroundId == Products.Night)
    coins = coins * 2;         //ברקע Night המטבעות כפולים
```

### ניתוק וחיבור מחדש

**לקוח — זיהוי הניתוק** (`Client.cs`, `ServerDisconnected`):

```csharp
await CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
{
    if (Disconnected != null)
        Disconnected();
});
```

**לקוח — חזרה לתפריט** (`Pages/ConnectDialog.xaml.cs`, `ServerLost`):

```csharp
Frame frame = (Frame)Window.Current.Content;
frame.Navigate(typeof(MenuPage), "lost");
```

**לקוח — חלון החיבור נפתח שוב** (`Pages/MenuPage.xaml.cs`, `MenuPage_Loaded`):

```csharp
if (GameManager.Client != null && GameManager.Client.Connected)
    return; //כבר מחוברים
if (ConnectDialog.IsOpen)
    return; //החלון כבר פתוח

ConnectDialog.IsOpen = true;
await new ConnectDialog(connectionLost).ShowAsync();
```

**לקוח — שליחה** (`Pages/ConnectDialog.xaml.cs`, `ConnectButton_Click`):

```csharp
//חיבור מחדש אחרי ניתוק: מתחברים שוב עם השם והסיסמה ששמורים במשחק
if (GameManager.User != null)
{
    User user = new User();
    user.UserName = GameManager.User.UserName;
    user.UserPassword = GameManager.User.UserPassword;
    client.MessageArrived += ResumeAnswer;
    client.Send("ResumeSession", JsonSerializer.Serialize(user));
}
```

**שרת** (`GameServer/Server.cs`, `MessageReceived`):

```csharp
else if (command == "Login" || command == "ResumeSession")
    Login(player, data); //חיבור מחדש אחרי ניתוק = התחברות עם השם והסיסמה ששמורים במשחק
```

**מסד הנתונים**: אותה שאילתה כמו ב"התחברות" (`DBProject/DataBase.cs`, `Login`), כי `ResumeSession` קורא לאותה פעולה בשרת.

**לקוח — התשובה** (`Pages/ConnectDialog.xaml.cs`, `ResumeAnswer`):

```csharp
if (command == "LoginOk")
{
    User user = JsonSerializer.Deserialize<User>(data);
    user.UserPassword = GameManager.User.UserPassword; //השרת לא מחזיר סיסמה, אז שומרים את הישנה לחיבור מחדש הבא
    GameManager.User = user;
    GameManager.Client.MessageArrived -= ResumeAnswer;
}
else if (command == "LoginFailed")
{
    GameManager.User = null; //צריך להתחבר שוב בדף ההתחברות
    GameManager.Client.MessageArrived -= ResumeAnswer;
}
```
