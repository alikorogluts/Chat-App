namespace chatApi.Dto.AdminDtos
{
    public class GetAdminDashBoard
    {
        public List<DashboardStatDto> Stats { get; set; } = [];
        public List<MonthlyComplaintDto> MonthlyComplaints { get; set; } = [];
    }
    public class DashboardStatDto
    {
        public string Title { get; set; } = string.Empty;           // Örn: "Toplam Şikayet"
        public int Value { get; set; }              // Örn: 128
        public string Change { get; set; } = string.Empty;          // Örn: "+12%"
        public string Icon { get; set; } = string.Empty;            // Örn: "📝"
    }
    public class MonthlyComplaintDto
    {
        public string Month { get; set; } = string.Empty;           // Örn: "Ocak"
        public int Count { get; set; }              // Örn: 12
    }

}
