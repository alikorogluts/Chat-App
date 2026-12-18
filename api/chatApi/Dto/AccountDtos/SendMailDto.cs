namespace chatApi.Dto.AccountDtos
{
    public class SendMailDto
    {
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public IFormFile? File { get; set; }
    }
}
