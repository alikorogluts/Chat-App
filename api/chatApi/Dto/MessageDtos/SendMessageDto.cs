using Microsoft.AspNetCore.Mvc;

namespace chatApi.Dto.MessageDtos
{
    public class SendMessageDto
    {
        [FromForm]
        public string? Text { get; set; }

        [FromForm]
        public int ReceiverId { get; set; }
        [FromForm]
        public IFormFile? file { get; set; }
    }
}
