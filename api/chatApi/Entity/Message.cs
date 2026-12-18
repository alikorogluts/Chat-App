namespace chatApi.Entity
{
    public class Message
    {
        public int MessageId { get; set; }
        public string Text { get; set; } = string.Empty;
        public bool IsRead { get; set; } = true;
        public DateTime SendTime { get; set; }
        public DateTime ReadTime { get; set; }

        public int SenderId { get; set; }
        public User Sender { get; set; } = null!;
        public string? FileUrl { get; set; }

        public int ReceiverId { get; set; }
        public User Receiver { get; set; } = null!;
    }
}
