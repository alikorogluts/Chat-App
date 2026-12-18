namespace chatApi.Dto.AccountDtos
{
    public class ChangeEmailDto
    {
        public string NewEmail { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
