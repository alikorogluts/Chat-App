namespace chatApi.Dto.AdminDtos
{
    public class SingleBackgrounds
    {
        public int ImageId { get; set; }
        public string MobileUrl { get; set; } = string.Empty;
        public string WebUrl { get; set; } = string.Empty;

    }

    public class GetBackgrounds
    {
        public List<SingleBackgrounds> Images { get; set; } = [];
    }

    public class ResultSaveMessage
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int Id { get; set; }
    }
}
