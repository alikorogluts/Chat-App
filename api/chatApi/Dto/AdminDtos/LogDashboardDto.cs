using static chatApi.Dto.AdminDtos.LogDashboardDto;

namespace chatApi.Dto.AdminDtos
{
    public class LogDashboardDto
    {
        public List<LogStatDto> Stats { get; set; } = [];
        public List<string> Types { get; set; } = [];
        public List<DisplayLogDto> Logs { get; set; } = [];
    }

    public class LogStatDto
    {
        public string Title { get; set; } = string.Empty;
        public int Value { get; set; }
        public string Change { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
    }

    public class DisplayLogDto
    {
        public int Id { get; set; }
        public string Timestamp { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string User { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string Ip { get; set; } = string.Empty;
    }

}
