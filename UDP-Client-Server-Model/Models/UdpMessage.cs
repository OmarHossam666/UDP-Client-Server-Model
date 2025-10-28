using System;

namespace UDPCommunicationSystem
{
    public class UdpMessage
    {
        public string MessageId { get; set; } = Guid.NewGuid().ToString();
        public required string Type { get; set; } // "DATA", "ACK", "HEARTBEAT"
        public required string Content { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public required string Sender { get; set; }
        public int SequenceNumber { get; set; }
    }
}