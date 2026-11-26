using System;
using System.Collections.Generic;
using System.Text;
using Windows.ApplicationModel.Core;
using Windows.UI.Core;
using WatsonTcp;

namespace BrainFreeze
{
    //הלקוח: החיבור של המשחק לשרת.
    //כל הודעה היא פקודה (ב-Metadata["Command"]) ומידע (טקסט, בדרך כלל JSON של מחלקה מ-DBProject.Models), כמו בשרת
    public class Client : WatsonTcpClient
    {
        public const int Port = 9000; //הפורט של השרת (אותו מספר כמו ב-Program.cs של השרת)

        public event Action<string, string> MessageArrived; //הגיעה הודעה מהשרת (פקודה, מידע). הדפים נרשמים אליו
        public event Action Disconnected;                   //החיבור לשרת נקטע

        public Client(string serverIp, int serverPort) : base(serverIp, serverPort)
        {
            Events.MessageReceived += MessageReceived;
            Events.ServerDisconnected += ServerDisconnected;
        }

        //שולחת לשרת פקודה ומידע
        public async void Send(string command, string data)
        {
            if (!Connected)
                return; //אין חיבור: האירוע Disconnected כבר מטפל בזה

            Dictionary<string, object> metadata = new Dictionary<string, object>();
            metadata.Add("Command", command);
            try
            {
                await SendAsync(data, metadata);
            }
            catch (Exception)
            {
                //החיבור נקטע באמצע השליחה: האירוע Disconnected יטפל בזה
            }
        }

        private async void MessageReceived(object sender, MessageReceivedEventArgs e)
        {
            string command = e.Metadata["Command"].ToString(); //הפקודה נשלחה ב-Metadata
            string data = Encoding.UTF8.GetString(e.Data);      //המידע עצמו, מבתים לטקסט

            //ההודעה מגיעה ב-thread של הרשת. מעבירים אותה ל-thread של המסך, כי רק בו מותר לשנות את הדפים
            await CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                if (MessageArrived != null)
                    MessageArrived(command, data);
            });
        }

        private async void ServerDisconnected(object sender, DisconnectionEventArgs e)
        {
            await CoreApplication.MainView.CoreWindow.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                if (Disconnected != null)
                    Disconnected();
            });
        }
    }
}
