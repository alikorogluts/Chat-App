namespace chatApi.Entity
{
    public class User
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public string Password { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public Role Role { get; set; }=Role.user;

        public bool IsSuspended { get; set; } = false;
        public bool IsOnline { get; set; }
        public DateTime LastSeen { get; set; } = DateTime.Now;
        public ICollection <Message> SentMessages { get; set; } = [];
        public ICollection<Message> ReceivedMessages { get; set; } = [];
        public DateTime CreatedAt { get; set; }
    }
    public enum  Role{
        user,
        admin,
    }

}
