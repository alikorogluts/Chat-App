namespace chatApi.Dto.MessageDtos
{
    public class UpdateMessageDto
    {
        public int MessageId { get; set; }
        public string Text { get; set; } = string.Empty;
    }
}
