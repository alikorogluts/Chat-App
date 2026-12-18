namespace chatApi.Dto.AccountDtos
{
    public class ResetPasswordDto
    {
        public string Email { get; set; } = string.Empty;
        [System.ComponentModel.DataAnnotations.StringLength(128, MinimumLength = 10)]
        public string NewPassword { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;

    }
}
