using chatApi.Dto.AdminDtos;
using chatApi.Entity;
using System.Security.Claims;

namespace chatApi.Service
{
    public interface IService
    {
        Task<(bool Success, string Message)> SendEmailAsync(string toEmail, string subject, string body);
    }
    public interface IAdminAccessValidator
    {
        Task<bool> ValidateAdminAccessAsync(ClaimsPrincipal user);
    }
    public interface IUserService
    {
        Task<User?> GetByIdAsync(int userId);
    }

    public interface IAdminDashboard
    {
        Task<GetAdminDashBoard> GetAdminDashBoardAsync();
    }

    public interface IAdminComplaints
    {
        Task<GetComplaints> GetComplaints();
        Task<ResultMessage> DeleteComplaints(int ComplaintsId);
        Task<ResultMessage> UpdateComplaints(int ComplaintsId, ComplaintStatus status);
    }

    public interface IAdminUsers
    {
        Task<GetUsers> GetUsers();
        Task<ResultMessage> UpdateUserRole(int userId, Role role);
        Task<ResultMessage> SuspendUser(int userId);

    }

    public interface IAdminBackgrounds
    {
        Task<GetBackgrounds> GetBackgroundsAsync();
        Task<ResultSaveMessage> AddBackgroundAsync(string mobileUrl, string webUrl);
        Task<ResultMessage> DeleteBackgroundAsync(int id);
        Task<ResultMessage> UpdateBackgroundAsync(int id, string mobileUrl, string webUrl);

    }

    public interface IAdminLogs
    {
        Task<List<DisplayLogDto>> GetAllLogsAsync(DateTime? fromDate = null, DateTime? toDate = null);

    }
}// This interface defines the contract for a logging service that retrieves logs.
