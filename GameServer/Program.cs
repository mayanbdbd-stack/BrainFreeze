using GameServer;
using System.Net;
using System.Net.Sockets;

//התוכנית של השרת: מפעילה את השרת ומדפיסה את הכתובות שהשחקנים מקלידים במשחק
const int Port = 9000; //הפורט של השרת (אותו מספר כמו במשחק)

Server server = new Server(null, Port); //null = מקשיבים בכל כתובות ה-IP של המחשב

Console.WriteLine("BrainFreeze server is running on port " + Port);
Console.WriteLine("Players type one of these addresses in the game:");
foreach (IPAddress address in Dns.GetHostAddresses(Dns.GetHostName()))
{
    if (address.AddressFamily == AddressFamily.InterNetwork) //רק כתובות IPv4, כמו 192.168.1.20
        Console.WriteLine("  " + address + "   (from another computer on the network)");
}
Console.WriteLine("  127.0.0.1   (a game on this computer)");
Console.WriteLine("Press Enter to stop the server.");
Console.ReadLine();
