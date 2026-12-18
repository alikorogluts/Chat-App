using chatApi.Data;
using chatApi.Dto.AccountDtos;
using chatApi.Dto.LoginDtos;
using chatApi.Entity;
using chatApi.Service;
using chatApi.Service.UserServices;
using chatApi.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace chatApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account")]
    public class AccountController : ControllerBase
    {
        private readonly ChatDbContext _context;
        private readonly JwtSettings _jwtSettings;
        private readonly IService _service;
        public AccountController(ChatDbContext context, IOptions<JwtSettings> jwtOptions, IService service)
        {
            // Constructor logic can go here if needed
            _jwtSettings = jwtOptions.Value;
            _context = context;
            _service = service;
        }

        [HttpPost("Login")]
        public IActionResult Login([FromBody] LoginRequestDto loginRequest)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            if (loginRequest == null || string.IsNullOrEmpty(loginRequest.email) || string.IsNullOrEmpty(loginRequest.password))
            {
                Log.Warning("Login isteği eksik veya geçersiz | Action=Login | IP={IP}", ipAddress);
                return BadRequest("Invalid login request.");
            }

            var user = _context.Users.FirstOrDefault(u => u.Email == loginRequest.email);
            if (user == null)
            {
                Log.Error("Login başarısız: kullanıcı bulunamadı | Action=Login | Email={Email} | IP={IP}", loginRequest.email, ipAddress);
                return Unauthorized("Invalid username or password.");
            }
            if (user.IsSuspended)
            {
                Log.Error("Login başarısız: kullanıcı hesabı askıda |Action=Login | Email={Email} |IP={IP}|UserSuspended{UserSuspended}",loginRequest.email,ipAddress,user.IsSuspended);
                return Unauthorized("User account suspended");
            }

            var passwordHasher = new PasswordHasher<Entity.User>();
            var result = passwordHasher.VerifyHashedPassword(user, user.Password, loginRequest.password);

            if (result != PasswordVerificationResult.Success)
            {
                Log.Error("Login başarısız: kullanıcı bulunamadı | Action=Login | Email={Email} | IP={IP}", loginRequest.email, ipAddress);
                return Unauthorized("Invalid username or password.");
            }

            var claims = new[]
            {
        new Claim("sub", user.UserId.ToString()),
        new Claim(ClaimTypes.Role, user.Role.ToString() ?? "User")
    };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiresInMinutes),
                claims: claims,
                signingCredentials: creds);

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            // Token'ı HttpOnly cookie olarak set et
            Response.Cookies.Append("token", tokenString, new CookieOptions
            {
                HttpOnly = true,
                Secure = true, // Production'da mutlaka HTTPS olmalı
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddMinutes(_jwtSettings.ExpiresInMinutes)
            });
            Log.Information("Login başarılı | Action=Login | User={User} | Role={Role} | IP={IP}", user.Username, user.Role.ToString(), ipAddress);

            // Token'ı response body'de dönme, sadece kullanıcı bilgilerini dönebilirsin
            return Ok(new
            {
                message = "Giriş başarılı",
                user = new { id = user.UserId, username = user.Username, email = user.Email }
            });
        }

        [HttpPost("Register")]
        public IActionResult Register([FromBody] RegisterRequestDto registerRequest)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            if (registerRequest == null ||
                string.IsNullOrWhiteSpace(registerRequest.email) ||
                string.IsNullOrWhiteSpace(registerRequest.password) ||
                string.IsNullOrWhiteSpace(registerRequest.code) ||
                string.IsNullOrWhiteSpace(registerRequest.userName))
            {
                Log.Warning("Kayıt isteği eksik veya geçersiz | Action=Register | IP={IP}", ipAddress);
                return BadRequest(new { success = false, message = "Eksik veya geçersiz kayıt bilgisi." });
            }

            var existingUser = _context.Users.FirstOrDefault(u => u.Email == registerRequest.email);
            if (existingUser != null)
            {
                Log.Error("Kayıt başarısız: e-posta zaten kayıtlı | Action=Register | Email={Email} | IP={IP}", registerRequest.email, ipAddress);
                return Conflict(new { success = false, message = "Bu e-posta adresi zaten kayıtlı." });
            }

            var codeEntry = _context.VerificationCodes.FirstOrDefault(vc =>
                vc.Email == registerRequest.email &&
                vc.Code == registerRequest.code &&
                !vc.IsUsed &&
                vc.Type == VerificationType.Register &&
                vc.ExpiresAt > DateTime.UtcNow);

            if (codeEntry == null)
            {
                Log.Warning("Kayıt başarısız: doğrulama kodu hatalı veya süresi dolmuş | Action=Register | Email={Email} | IP={IP}", registerRequest.email, ipAddress);
                return NotFound(new { success = false, message = "Doğrulama kodu geçersiz veya süresi dolmuş." });
            }

            var passwordHasher = new PasswordHasher<User>();
            var newUser = new User
            {
                Username = registerRequest.userName,
                Email = registerRequest.email,

            };

            newUser.Password = passwordHasher.HashPassword(newUser, registerRequest.password);
            _context.Users.Add(newUser);

            // Kod kullanılmasın diye işaretle
            codeEntry.IsUsed = true;
            _context.VerificationCodes.Update(codeEntry);

            _context.SaveChanges();
            Log.Information("Kayıt başarılı | Action=Register | User={User} | Email={Email} | IP={IP}", newUser.Username, newUser.Email, ipAddress);
            return Ok(new
            {
                success = true,
                message = "Kayıt işlemi başarılı.",
                userId = newUser.UserId,
                userName = newUser.Username
            });
        }

        [HttpPost("Logout")]
        public IActionResult Logout()
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            Response.Cookies.Delete("token");

            Log.Information("Kullanıcı çıkış yaptı | Action=Logout | User={User} | IP={IP}", userName, ipAddress);

            return Ok(new { message = "Çıkış başarılı." });
        }

        [Authorize]
        [HttpGet("GetUserRole")]
        public IActionResult GetUserRole()
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null)
            {
                Log.Warning("Rol bilgisi alınamadı: kimlik claim'i eksik | Action=GetUserRole | User={User} | IP={IP}", userName, ipAddress);
                return Unauthorized("Kullanıcı kimliği bulunamadı.");
            }

            if (!int.TryParse(userIdClaim.Value, out int userId))
            {
                Log.Warning("Rol bilgisi alınamadı: userId parse edilemedi | Action=GetUserRole | User={User} | ClaimValue={ClaimValue} | IP={IP}",
                    userName, userIdClaim.Value, ipAddress);
                return BadRequest("Geçersiz kullanıcı ID'si.");
            }

            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);
            if (user == null)
            {
                Log.Error("Rol bilgisi alınamadı: kullanıcı bulunamadı | Action=GetUserRole | UserId={UserId} | IP={IP}", userId, ipAddress);
                return NotFound("Kullanıcı bulunamadı.");
            }

            Log.Information("Rol bilgisi alındı | Action=GetUserRole | User={User} | Role={Role} | IP={IP}", user.Username, user.Role.ToString(), ipAddress);

            return Ok(new
            {
                role = user.Role.ToString() ?? "User",
            });
        }

        [Authorize]
        [HttpGet("GetUser")]
        public IActionResult GetUser(string userId)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var currentUser = User.Identity?.Name ?? "anonymous";

            if (string.IsNullOrEmpty(userId))
            {
                Log.Warning("GetUser isteği başarısız: boş kullanıcı ID | Action=GetUser | Requester={Requester} | IP={IP}", currentUser, ipAddress);
                return BadRequest("Kullanıcı ID'si boş olamaz.");
            }

            if (!int.TryParse(userId, out int id))
            {
                Log.Warning("GetUser isteği başarısız: geçersiz ID formatı | Action=GetUser | Requester={Requester} | SuppliedID={SuppliedID} | IP={IP}",
                    currentUser, userId, ipAddress);
                return BadRequest("Geçersiz ID formatı.");
            }

            var user = _context.Users.FirstOrDefault(u => u.UserId == id);
            if (user == null)
            {
                Log.Error("GetUser isteği başarısız: kullanıcı bulunamadı | Action=GetUser | RequestedId={RequestedId} | IP={IP}", id, ipAddress);
                return BadRequest("Kullanıcı bulunamadı.");
            }

            Log.Information("GetUser başarılı | Action=GetUser | RequestedId={RequestedId} | FoundUser={FoundUser} | IsOnline={IsOnline} | IP={IP}",
                id, user.Username, user.IsOnline, ipAddress);

            return Ok(new
            {
                userId = user.UserId,
                username = user.Username,
                isOnline = user.IsOnline
            });
        }

        [AllowAnonymous]
        [HttpPost("SendCode")]
        public async Task<IActionResult> SendCode([FromBody] VerificationCodeRequestDto request)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var actionType = request.Type.ToString();

            if (string.IsNullOrWhiteSpace(request.Email))
            {
                Log.Warning("SendCode başarısız: boş email | Action=SendCode | VerificationType={Type} | IP={IP}", actionType, ipAddress);
                return BadRequest(new { success = false, message = "Email boş olamaz." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
            {
                if (request.Type == VerificationType.PasswordReset)
                {
                    Log.Warning("SendCode başarısız: kullanıcı bulunamadı (şifre sıfırlama) | Action=SendCode | Email={Email} | Type={Type} | IP={IP}",
                        request.Email, actionType, ipAddress);
                    return BadRequest(new { success = false, message = "Kullanıcı bulunamadı." });
                }
            }
            else
            {
                if (request.Type == VerificationType.Register || request.Type == VerificationType.EmailChange)
                {
                    Log.Warning("SendCode başarısız: zaten kayıtlı email | Action=SendCode | Email={Email} | Type={Type} | IP={IP}",
                        request.Email, actionType, ipAddress);
                    return BadRequest(new { success = false, message = "Bu email zaten kayıtlı." });
                }
            }

            string verifyCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            var codeEntry = new VerificationCode
            {
                Email = request.Email,
                Code = verifyCode,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(2),
                IsUsed = false,
                Type = request.Type
            };

            _context.VerificationCodes.Add(codeEntry);
            await _context.SaveChangesAsync();

            var message = $"Kodunuz: {verifyCode} (2 dakika geçerlidir)";
            var result = await _service.SendEmailAsync(request.Email, "Doğrulama Kodu", message);

            if (!result.Success)
            {
                _context.VerificationCodes.Remove(codeEntry);
                await _context.SaveChangesAsync();
                Log.Error("SendCode başarısız: e-posta gönderimi başarısız | Action=SendCode | Email={Email} | Type={Type} | IP={IP}",
                    request.Email, actionType, ipAddress);
                return BadRequest(result);
            }

            Log.Information("SendCode başarılı: doğrulama kodu gönderildi | Action=SendCode | Email={Email} | Type={Type} | IP={IP}",
                request.Email, actionType, ipAddress);

            return Ok(new { success = result.Success, message = result.Message });
        }

        [AllowAnonymous]
        [HttpPut("ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPasswordDto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            if (resetPasswordDto == null || string.IsNullOrEmpty(resetPasswordDto.Email) || string.IsNullOrEmpty(resetPasswordDto.Code))
            {
                Log.Warning("Şifre sıfırlama isteği geçersiz | Action=ResetPassword | Email={Email} | IP={IP}",
                    resetPasswordDto?.Email ?? "null", ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz istek." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == resetPasswordDto.Email);
            if (user == null)
            {
                Log.Error("Şifre sıfırlama başarısız: kullanıcı bulunamadı | Action=ResetPassword | Email={Email} | IP={IP}",
                    resetPasswordDto.Email, ipAddress);
                return BadRequest(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            var code = await _context.VerificationCodes.FirstOrDefaultAsync(vc =>
                vc.Email == resetPasswordDto.Email &&
                vc.Code == resetPasswordDto.Code &&
                !vc.IsUsed &&
                vc.Type == VerificationType.PasswordReset &&
                vc.ExpiresAt > DateTime.UtcNow);

            if (code == null)
            {
                Log.Warning("Şifre sıfırlama başarısız: kod geçersiz veya süresi dolmuş | Action=ResetPassword | Email={Email} | IP={IP}",
                    resetPasswordDto.Email, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz veya süresi dolmuş kod." });
            }

            string newPassword = resetPasswordDto.NewPassword;
            var passwordHasher = new PasswordHasher<Entity.User>();
            user.Password = passwordHasher.HashPassword(user, newPassword);

            code.IsUsed = true;

            _context.Users.Update(user);
            _context.VerificationCodes.Update(code);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Şifre güncellendi." });
        }

        [Authorize]
        [HttpPut("ChangePassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int UserId))
            {
                Log.Warning("Şifre değiştirme: userId parse edilemedi | Action=ChangePassword | User={User} | ClaimValue={ClaimValue} | IP={IP}",
                    userName, userIdClaim, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz istek." });
            }

            if (changePasswordDto == null || string.IsNullOrEmpty(changePasswordDto.OldPassword) || string.IsNullOrEmpty(changePasswordDto.NewPassword))
            {
                Log.Warning("Şifre değiştirme: eksik alanlar | Action=ChangePassword | User={User} | IP={IP}", userName, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz istek." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == UserId);
            if (user == null)
            {
                Log.Error("Şifre değiştirme: kullanıcı bulunamadı | Action=ChangePassword | UserId={UserId} | IP={IP}", UserId, ipAddress);
                return BadRequest(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            var passwordHasher = new PasswordHasher<Entity.User>();
            var result = passwordHasher.VerifyHashedPassword(user, user.Password, changePasswordDto.OldPassword);
            if (result != PasswordVerificationResult.Success)
            {
                Log.Warning("Şifre değiştirme: eski şifre hatalı | Action=ChangePassword | User={User} | IP={IP}", user.Username, ipAddress);
                return BadRequest(new { success = false, message = "Eski şifre yanlış." });
            }

            user.Password = passwordHasher.HashPassword(user, changePasswordDto.NewPassword);
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            Log.Information("Şifre başarıyla değiştirildi | Action=ChangePassword | User={User} | IP={IP}", user.Username, ipAddress);

            return Ok(new { success = true, message = "Şifre başarıyla değiştirildi." });
        }

        [Authorize]
        [HttpPut("ChangeEmail")]
        public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailDto changeEmailDto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int UserId))
            {
                Log.Warning("ChangeEmail: kullanıcı ID parse edilemedi | Action=ChangeEmail | User={User} | ClaimValue={ClaimValue} | IP={IP}",
                    userName, userIdClaim, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz istek." });
            }

            if (changeEmailDto == null ||
                string.IsNullOrEmpty(changeEmailDto.NewEmail) ||
                string.IsNullOrEmpty(changeEmailDto.Code) ||
                string.IsNullOrEmpty(changeEmailDto.Password))
            {
                Log.Warning("ChangeEmail: eksik alanlar gönderildi | Action=ChangeEmail | User={User} | IP={IP}", userName, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz istek." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == UserId);
            if (user == null)
            {
                Log.Error("ChangeEmail başarısız: kullanıcı bulunamadı | Action=ChangeEmail | UserId={UserId} | IP={IP}", UserId, ipAddress);
                return BadRequest(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            var code = await _context.VerificationCodes.FirstOrDefaultAsync(vc =>
                vc.Email == changeEmailDto.NewEmail &&
                vc.Code == changeEmailDto.Code &&
                !vc.IsUsed &&
                vc.Type == VerificationType.EmailChange &&
                vc.ExpiresAt > DateTime.UtcNow);

            if (code == null)
            {
                Log.Warning("ChangeEmail başarısız: doğrulama kodu geçersiz | Action=ChangeEmail | User={User} | NewEmail={NewEmail} | IP={IP}",
                    user.Username, changeEmailDto.NewEmail, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz veya süresi dolmuş kod." });
            }

            var passwordHasher = new PasswordHasher<Entity.User>();
            var result = passwordHasher.VerifyHashedPassword(user, user.Password, changeEmailDto.Password);
            if (result != PasswordVerificationResult.Success)
            {
                Log.Warning("ChangeEmail başarısız: şifre hatalı | Action=ChangeEmail | User={User} | IP={IP}", user.Username, ipAddress);
                return BadRequest(new { success = false, message = "Şifre yanlış." });
            }

            user.Email = changeEmailDto.NewEmail;
            code.IsUsed = true;

            _context.Users.Update(user);
            _context.VerificationCodes.Update(code);
            await _context.SaveChangesAsync();

            Log.Information("ChangeEmail başarılı | Action=ChangeEmail | User={User} | NewEmail={NewEmail} | IP={IP}", user.Username, user.Email, ipAddress);

            return Ok(new { success = true, message = "E-posta başarıyla değiştirildi." });
        }

        [Authorize]
        [HttpPut("ChangeUserName")]
        public async Task<IActionResult> ChangeUserName([FromBody] ChangeUserNameDto changeUserNameDto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int UserId))
            {
                Log.Warning("ChangeUserName: kullanıcı ID parse edilemedi | Action=ChangeUserName | User={User} | ClaimValue={ClaimValue} | IP={IP}",
                    userName, userIdClaim, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz kullanıcı ID." });
            }

            if (changeUserNameDto == null ||
                string.IsNullOrEmpty(changeUserNameDto.NewUserName) ||
                string.IsNullOrWhiteSpace(changeUserNameDto.Password))
            {
                Log.Warning("ChangeUserName: eksik alanlar gönderildi | Action=ChangeUserName | User={User} | IP={IP}", userName, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz istek." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == UserId);
            if (user == null)
            {
                Log.Error("ChangeUserName: kullanıcı bulunamadı | Action=ChangeUserName | UserId={UserId} | IP={IP}", UserId, ipAddress);
                return BadRequest(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            var passwordHasher = new PasswordHasher<Entity.User>();
            var result = passwordHasher.VerifyHashedPassword(user, user.Password, changeUserNameDto.Password);
            if (result != PasswordVerificationResult.Success)
            {
                Log.Warning("ChangeUserName başarısız: şifre hatalı | Action=ChangeUserName | User={User} | IP={IP}", user.Username, ipAddress);
                return BadRequest(new { success = false, message = "Şifre yanlış." });
            }

            user.Username = changeUserNameDto.NewUserName;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            Log.Information("ChangeUserName başarılı | Action=ChangeUserName | OldUsername={OldUsername} | NewUsername={NewUsername} | IP={IP}",
                userName, changeUserNameDto.NewUserName, ipAddress);

            return Ok(new { success = true, message = "Kullanıcı adı başarıyla değiştirildi." });
        }

    }

}
