using chatApi.Entity;

namespace chatApi.Dto.AccountDtos
{
    public class VerificationCodeRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public VerificationType Type { get; set; }
    }

}
