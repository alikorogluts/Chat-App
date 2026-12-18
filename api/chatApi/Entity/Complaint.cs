namespace chatApi.Entity
{
    public class Complaint
    {
        public int ComplaintId { get; set; }
        public int UserId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public ComplaintStatus Status { get; set; } = ComplaintStatus.Pending;

        public string? FileUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigasyon
        public User User { get; set; } = null!;
    }

    public enum ComplaintStatus
    {
        Pending,      // Beklemede
        InProgress,   // İşlemde
        Resolved      // Çözüldü
    }

}
