namespace chatApi.Entity
{
    public class VerificationCode
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; }

        public VerificationType Type { get; set; } // enum: Register, PasswordReset, EmailChange
    }
    public enum VerificationType
    {
        Register,
        PasswordReset,
        EmailChange
    }

}
