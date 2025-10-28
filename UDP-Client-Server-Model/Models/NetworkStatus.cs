using System;

namespace UDPCommunicationSystem
{
    public class NetworkStatus
    {
        public int MessagesSent { get; set; }
        public int MessagesReceived { get; set; }
        public int AcksReceived { get; set; }
        public int Errors { get; set; }
        public DateTime LastActivity { get; set; }
    }
}