using System.Security.Claims;

namespace chatApi.Service.AdminServices
{
    public class AdminAccessValidator : IAdminAccessValidator
    {
        private readonly IUserService _userService;
        private readonly ILogger<AdminAccessValidator> _logger;

        public AdminAccessValidator(IUserService userService, ILogger<AdminAccessValidator> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        public async Task<bool> ValidateAdminAccessAsync(ClaimsPrincipal user)
        {
            var userIdStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var tokenRoleStr = user.FindFirst(ClaimTypes.Role)?.Value;

            _logger.LogInformation("Admin erişim kontrolü başlatıldı: UserId={UserId}, TokenRole={TokenRole}", userIdStr, tokenRoleStr);

            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                _logger.LogWarning("Token geçersiz: UserId parse edilemedi.");
                return false;
            }

            var dbUser = await _userService.GetByIdAsync(userId);
            if (dbUser == null)
            {
                _logger.LogWarning("Kullanıcı veritabanında bulunamadı: UserId={UserId}", userId);
                return false;
            }

            if (dbUser.Role != Entity.Role.admin)
            {
                _logger.LogWarning("Kullanıcının veritabanındaki rolü admin değil: UserId={UserId}, ActualRole={ActualRole}", userId, dbUser.Role);
                return false;
            }

            var roleMatch = string.Equals(tokenRoleStr, "admin", StringComparison.OrdinalIgnoreCase);
            _logger.LogInformation("Token rolü ve veritabanı rolü karşılaştırıldı: {RoleMatch}", roleMatch);

            return roleMatch;
        }

    }
}
