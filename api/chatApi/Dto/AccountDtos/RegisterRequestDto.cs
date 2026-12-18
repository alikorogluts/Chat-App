namespace chatApi.Dto.LoginDtos
{
    public class RegisterRequestDto
    {
        public string code { get; set; } = string.Empty;
        public string userName { get; set; } = string.Empty;
        public string password { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
    }
}
