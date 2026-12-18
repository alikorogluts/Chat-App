using chatApi.Data;
using chatApi.Dto.AdminDtos;
using Microsoft.EntityFrameworkCore;

namespace chatApi.Service.AdminServices.Dashboard
{

    public class AdminDashBoard : IAdminDashboard
    {
        private ChatDbContext _chatDbContext;

        public AdminDashBoard(ChatDbContext chatDbContext)
        {
            _chatDbContext = chatDbContext;
        }

        public async Task<GetAdminDashBoard> GetAdminDashBoardAsync()
        {
            var now = DateTime.UtcNow;
            var currentMonthStart = new DateTime(now.Year, now.Month, 1);
            var previousMonthStart = currentMonthStart.AddMonths(-1);
            var nextMonthStart = currentMonthStart.AddMonths(1);

            // Güncel toplamlar
            var totalComplaints = await _chatDbContext.Complaints.CountAsync();
            var totalUsers = await _chatDbContext.Users.CountAsync();
            var totalMessages = await _chatDbContext.Messages.CountAsync();

            // Ay bazlı veriler
            var currentMonthComplaints = await _chatDbContext.Complaints
                .CountAsync(c => c.CreatedAt >= currentMonthStart && c.CreatedAt < nextMonthStart);

            var previousMonthComplaints = await _chatDbContext.Complaints
                .CountAsync(c => c.CreatedAt >= previousMonthStart && c.CreatedAt < currentMonthStart);

            var currentMonthUsers = await _chatDbContext.Users
                .CountAsync(u => u.CreatedAt >= currentMonthStart && u.CreatedAt < nextMonthStart);

            var previousMonthUsers = await _chatDbContext.Users
                .CountAsync(u => u.CreatedAt >= previousMonthStart && u.CreatedAt < currentMonthStart);

            var currentMonthMessages = await _chatDbContext.Messages
                .CountAsync(m => m.SendTime >= currentMonthStart && m.SendTime < nextMonthStart);

            var previousMonthMessages = await _chatDbContext.Messages
                .CountAsync(m => m.SendTime >= previousMonthStart && m.SendTime < currentMonthStart);

            // Değişim hesaplama fonksiyonu
            string CalculateChange(int current, int previous)
            {
                if (previous == 0)
                    return current > 0 ? "+100%" : "0%";
                var diff = current - previous;
                var percent = diff / (double)previous * 100;
                return (percent >= 0 ? "+" : "") + percent.ToString("0") + "%";
            }

            var stats = new List<DashboardStatDto>
    {
        new DashboardStatDto
        {
            Title = "Toplam Şikayet",
            Value = totalComplaints,
            Change = CalculateChange(currentMonthComplaints, previousMonthComplaints),
            Icon = "📝"
        },
        new DashboardStatDto
        {
            Title = "Toplam Kullanıcı",
            Value = totalUsers,
            Change = CalculateChange(currentMonthUsers, previousMonthUsers),
            Icon = "👥"
        },
        new DashboardStatDto
        {
            Title = "Toplam Mesaj",
            Value = totalMessages,
            Change = CalculateChange(currentMonthMessages, previousMonthMessages),
            Icon = "💬"
        }
    };

            var monthlyComplaints = await _chatDbContext.Complaints
                .GroupBy(c => new { c.CreatedAt.Year, c.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new MonthlyComplaintDto
                {
                    Month = new DateTime(g.Key.Year, g.Key.Month, 1)
                                .ToString("MMMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
                    Count = g.Count()
                })
                .ToListAsync();

            return new GetAdminDashBoard
            {
                Stats = stats,
                MonthlyComplaints = monthlyComplaints
            };
        }
    }
}
