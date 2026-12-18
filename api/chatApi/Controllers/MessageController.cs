using chatApi.Data;
using chatApi.Dto.AccountDtos;
using chatApi.Dto.MessageDtos;
using chatApi.Hubs;
using chatApi.Service;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Serilog;
using System.Security.Claims;
using System.Threading;
using static System.Net.Mime.MediaTypeNames;

namespace chatApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MessageController : ControllerBase
    {
        private readonly ChatDbContext _context;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly IService _service;

        public MessageController(ChatDbContext context, IHubContext<ChatHub> hubContext, IService service)
        {
            _context = context;
            _hubContext = hubContext;
            _service = service;
        }
        [HttpGet("/uploads/{folder}/{name}")]
        public async Task<IActionResult> Download(string folder, string name)
        {
            var path = $"uploads/{folder}/{name}";
            if (!ValidPath(path) || !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                return NotFound();
            var allowed = await _context.Messages.AnyAsync(m => m.FileUrl == path &&
                (m.SenderId == id || m.ReceiverId == id)) ||
                (User.IsInRole("admin") && await _context.Complaints.AnyAsync(x => x.FileUrl == path));
            var file = Path.Combine(Directory.GetCurrentDirectory(), "Attachments", path);
            if (!allowed || !System.IO.File.Exists(file)) return NotFound();
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers.CacheControl = "private, no-store";
            var type = Path.GetExtension(name) switch {
                ".png" => "image/png", ".gif" => "image/gif", ".webp" => "image/webp",
                ".jpg" or ".jpeg" => "image/jpeg", _ => "application/octet-stream"
            };
            return type == "application/octet-stream" ? PhysicalFile(file, type, name) : PhysicalFile(file, type);
        }

        private static bool ValidPath(string path) => System.Text.RegularExpressions.Regex.IsMatch(
            path, @"\Auploads/[a-f0-9]{2}/[a-f0-9]{32}\.(jpg|jpeg|png|gif|webp|pdf)\z");

        [HttpGet("GetBackground")]
        public IActionResult GetBackground()
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            try
            {
                var bg = _context.Backgrounds
                    .OrderBy(b => Guid.NewGuid())
                    .Select(b => new
                    {
                        MobilMode = b.Mobil,
                        WebMode = b.Web
                    })
                    .FirstOrDefault();

                if (bg == null)
                {
                    Log.Warning("Arka plan verisi bulunamadı | Action=GetBackground | User={User} | IP={IP}", userName, ipAddress);
                    return NotFound("Arka plan verisi bulunamadı.");
                }

                Log.Information("Arka plan verisi sunuldu | Action=GetBackground | User={User} | MobilMode={Mobil} | WebMode={Web} | IP={IP}",
                    userName, bg.MobilMode, bg.WebMode, ipAddress);

                return Ok(bg);
            }
            catch (Exception ex)
            {
                Log.Error("Arka plan verisi alınırken hata oluştu | Action=GetBackground | Error={Error} | User={User} | IP={IP}",
                    ex.Message, userName, ipAddress);
                return StatusCode(500, "Arka plan alınamadı.");
            }
        }

        [RequestSizeLimit(11 * 1024 * 1024)]
        [HttpPost("SendMessageWithFile")]
        public async Task<IActionResult> SendMessageWithFile([FromForm] SendMessageDto dto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var senderIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var senderName = User.Identity?.Name ?? "anonymous";

            if (!int.TryParse(senderIdClaim, out int senderId) || senderId <= 0 || dto.ReceiverId <= 0 ||
                (string.IsNullOrWhiteSpace(dto.Text) && dto.file == null))
            {
                Log.Warning("Mesaj gönderimi başarısız: eksik veya geçersiz veri | Action=SendMessageWithFile | Sender={Sender} | IP={IP}",
                    senderName, ipAddress);
                return BadRequest("Geçersiz mesaj verisi.");
            }

            if (senderId == dto.ReceiverId)
            {
                Log.Warning("Mesaj gönderimi başarısız: gönderen ve alıcı aynı | Action=SendMessageWithFile | Sender={Sender} | ReceiverId={ReceiverId} | IP={IP}",
                    senderName, dto.ReceiverId, ipAddress);
                return BadRequest("Gönderen ve alıcı aynı olamaz.");
            }

            string? savedFilePath = null;

            try
            {
                if (dto.file != null)
                {
                    var guid = Guid.NewGuid().ToString("N");
                    var subFolder = guid.Substring(0, 2);
                    var fileExtension = Path.GetExtension(dto.file.FileName).ToLowerInvariant();
                    if (!await AttachmentValidation.IsAllowedAsync(dto.file, allowPdf: true, HttpContext.RequestAborted))
                        return BadRequest("Desteklenmeyen dosya veya 10 MB sınırı aşıldı.");
                    var fileName = $"{guid}{fileExtension}";

                    var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "Attachments", "uploads", subFolder);
                    if (!Directory.Exists(uploadDir))
                        Directory.CreateDirectory(uploadDir);

                    var filePath = Path.Combine(uploadDir, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await dto.file.CopyToAsync(stream);
                    savedFilePath = $"uploads/{subFolder}/{fileName}";

                    Log.Information("Mesaj dosyası yüklendi | Action=SendMessageWithFile | Sender={Sender} | IP={IP}", senderName, ipAddress);
                }

                var message = new Entity.Message
                {
                    Text = dto.Text ?? "",
                    SendTime = DateTime.UtcNow,
                    SenderId = senderId,
                    ReceiverId = dto.ReceiverId,
                    IsRead = false,
                    ReadTime = DateTime.MinValue,
                    FileUrl = savedFilePath
                };

                _context.Messages.Add(message);
                await _context.SaveChangesAsync();

                var receiverName = _context.Users.FirstOrDefault(u => u.UserId == dto.ReceiverId)?.Username ?? "unknown";

                Log.Information("Mesaj gönderildi | Action=SendMessageWithFile | Sender={Sender} | Receiver={Receiver} | TextLength={TextLength} | FileIncluded={FileIncluded} | MessageId={MessageId} | IP={IP}",
                    senderName, receiverName, message.Text?.Length ?? 0, savedFilePath != null, message.MessageId, ipAddress);

                var messageHub = new
                {
                    messageId = message.MessageId,
                    senderName = senderName,
                    text = message.Text,
                    sendTime = message.SendTime,
                    senderId = message.SenderId,
                    receiverId = message.ReceiverId,
                    isRead = message.IsRead,
                    readTime = message.ReadTime,
                    fileUrl = message.FileUrl,
                    fileName = Path.GetFileName(message.FileUrl ?? "")
                };

                    await _hubContext.Clients.User(dto.ReceiverId.ToString()).SendAsync("ReceiveMessage", messageHub);

                return Ok(messageHub);
            }
            catch (Exception ex)
            {
                Log.Error("Mesaj gönderimi sırasında hata oluştu | Action=SendMessageWithFile | Sender={Sender} | Error={Error} | IP={IP}",
                    senderName, ex.Message, ipAddress);
                return StatusCode(500, "Mesaj gönderimi sırasında hata oluştu.");
            }
        }

        [HttpGet("GetMessage")]
        public async Task<IActionResult> GetMessage([FromQuery] int senderId)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var receiverIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var receiverName = User.Identity?.Name ?? "anonymous";

            if (!int.TryParse(receiverIdClaim, out int receiverId) || senderId <= 0)
            {
                Log.Warning("Mesaj listesi: geçersiz kullanıcı ID'leri | Action=GetMessage | Receiver={Receiver} | SenderId={SenderId} | IP={IP}",
                    receiverName, senderId, ipAddress);
                return BadRequest("Geçersiz kullanıcı ID'leri.");
            }

            try
            {
                var messages = await _context.Messages
                    .Where(m => (m.SenderId == senderId && m.ReceiverId == receiverId) ||
                                (m.SenderId == receiverId && m.ReceiverId == senderId))
                    .OrderBy(m => m.SendTime)
                    .Select(m => new
                    {
                        m.MessageId,
                        m.Text,
                        m.SendTime,
                        m.ReadTime,
                        m.IsRead,
                        m.SenderId,
                        SenderUsername = m.Sender.Username,
                        m.ReceiverId,
                        ReceiverUsername = m.Receiver.Username,
                        m.FileUrl
                    })
                    .ToListAsync();

                Log.Information("Mesajlar başarıyla listelendi | Action=GetMessage | Receiver={Receiver} | SenderId={SenderId} | MessageCount={Count} | IP={IP}",
                    receiverName, senderId, messages.Count, ipAddress);

                return Ok(messages);
            }
            catch (Exception ex)
            {
                Log.Error("Mesajlar alınırken hata oluştu | Action=GetMessage | Receiver={Receiver} | SenderId={SenderId} | Error={Error} | IP={IP}",
                    receiverName, senderId, ex.Message, ipAddress);
                return StatusCode(500, "Mesajlar alınırken hata oluştu.");
            }
        }

        [HttpGet("GetInbox")]
        public async Task<IActionResult> GetInbox()
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var receiverIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var receiverUsername = User.Identity?.Name ?? "anonymous";

            if (!int.TryParse(receiverIdClaim, out int receiverId))
            {
                Log.Warning("GetInbox başarısız: receiverId parse hatası | Action=GetInbox | Receiver={Receiver} | Claim={Claim} | IP={IP}",
                    receiverUsername, receiverIdClaim, ipAddress);
                return BadRequest("Geçersiz kullanıcı ID.");
            }

            try
            {
                var allMessages = await _context.Messages
                    .Where(m => m.SenderId == receiverId || m.ReceiverId == receiverId)
                    .Include(m => m.Sender)
                    .Include(m => m.Receiver)
                    .OrderByDescending(m => m.SendTime)
                    .ToListAsync();

                var inbox = allMessages
                    .GroupBy(m => new
                    {
                        User1 = Math.Min(m.SenderId, m.ReceiverId),
                        User2 = Math.Max(m.SenderId, m.ReceiverId)
                    })
                    .Select(g => g.OrderByDescending(m => m.SendTime).First())
                    .OrderByDescending(m => m.SendTime)
                    .Select(m => new
                    {
                        contactId = m.SenderId == receiverId ? m.ReceiverId : m.SenderId,
                        contactUsername = m.SenderId == receiverId ? m.Receiver.Username : m.Sender.Username,
                        contactOnline = m.SenderId == receiverId ? m.Receiver.IsOnline : m.Sender.IsOnline,
                        lastMessage = !string.IsNullOrEmpty(m.Text) ? m.Text : m.FileUrl,
                        fileUrl = m.FileUrl,
                        sendTime = m.SendTime,
                        isRead = m.IsRead
                    })
                    .ToList();

                Log.Information("Inbox listelendi | Action=GetInbox | Receiver={Receiver} | IP={IP} | ToplamKonusma={Count}",
                    receiverUsername, ipAddress, inbox.Count);

                return Ok(inbox);
            }
            catch (Exception ex)
            {
                Log.Error("Inbox alınırken hata oluştu | Action=GetInbox | Receiver={Receiver} | IP={IP} | Error={Error}",
                    receiverUsername, ipAddress, ex.Message);
                return StatusCode(500, "Inbox alınamadı.");
            }
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [RequestSizeLimit(11 * 1024 * 1024)]
        [HttpPost("SendMail")]
        public async Task<IActionResult> SendMail([FromForm] SendMailDto sendMailDto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            if (string.IsNullOrEmpty(sendMailDto.Subject) || string.IsNullOrEmpty(sendMailDto.Body))
            {
                Log.Warning("SendMail başarısız: boş içerik | Action=SendMail | User={User} | IP={IP}", userName, ipAddress);
                return BadRequest(new { success = false, message = "Mesaj içeriği boş olamaz." });
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int UserId))
            {
                Log.Warning("SendMail: userId parse edilemedi | Action=SendMail | User={User} | Claim={Claim} | IP={IP}", userName, userIdClaim, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz kullanıcı ID." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == UserId);
            if (user == null)
            {
                Log.Error("SendMail başarısız: kullanıcı bulunamadı | Action=SendMail | UserId={UserId} | IP={IP}", UserId, ipAddress);
                return NotFound(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            if (string.IsNullOrEmpty(user.Email))
            {
                Log.Warning("SendMail başarısız: email eksik | Action=SendMail | User={User} | IP={IP}", user.Username, ipAddress);
                return BadRequest(new { success = false, message = "Kullanıcının email adresi bulunamadı." });
            }

            string? savedFilePath = null;
            var supportEmail = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Email:Support"];
            if (string.IsNullOrWhiteSpace(supportEmail)) return StatusCode(503);
            if (sendMailDto.File != null)
            {
                const long maxFileSize = 10 * 1024 * 1024;
                if (sendMailDto.File.Length > maxFileSize)
                {
                    Log.Warning("SendMail başarısız: dosya boyutu fazla | Action=SendMail | FileSize={Size} | User={User} | IP={IP}",
                        sendMailDto.File.Length, user.Username, ipAddress);
                    return BadRequest(new { success = false, message = "Dosya boyutu 10 MB'tan büyük olamaz." });
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                var fileExtension = Path.GetExtension(sendMailDto.File.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(fileExtension) || !await AttachmentValidation.IsAllowedAsync(sendMailDto.File, allowPdf: false, HttpContext.RequestAborted))
                {
                    Log.Warning("SendMail başarısız: dosya uzantısı geçersiz | Action=SendMail | Extension={Extension} | User={User} | IP={IP}",
                        fileExtension, user.Username, ipAddress);
                    return BadRequest(new { success = false, message = "Sadece resim dosyaları yükleyebilirsiniz (jpg, png, webp, gif)." });
                }

                var guid = Guid.NewGuid().ToString("N");
                var subFolder = guid.Substring(0, 2);
                var fileName = $"{guid}{fileExtension}";

                var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "Attachments", "uploads", subFolder);
                if (!Directory.Exists(uploadDir))
                    Directory.CreateDirectory(uploadDir);

                var filePath = Path.Combine(uploadDir, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await sendMailDto.File.CopyToAsync(stream);

                savedFilePath = $"uploads/{subFolder}/{fileName}";

                Log.Information("SendMail dosyası yüklendi | Action=SendMail | User={User} | IP={IP}", user.Username, ipAddress);
            }

            await _context.Complaints.AddAsync(new Entity.Complaint
            {
                UserId = user.UserId,
                Subject = sendMailDto.Subject,
                Description = sendMailDto.Body,
                SubmittedAt = DateTime.UtcNow,
                FileUrl = savedFilePath
            });
            await _context.SaveChangesAsync();

            var emailContent = $@"
        Gönderen: {user.Email}
        Kullanıcı ID: {user.UserId}
        Kullanıcı Adı: {user.Username}

        İçerik:
        {sendMailDto.Body}
    ";

            var result = await _service.SendEmailAsync(
                supportEmail,
                sendMailDto.Subject,
                emailContent
            );

            if (!result.Success)
            {
                Log.Error("SendMail başarısız: e-posta gönderimi hatası | Action=SendMail | User={User} | Error={Error} | IP={IP}",
                    user.Username, result.Message, ipAddress);
                return BadRequest(new { success = false, message = result.Message });
            }

            Log.Information("SendMail başarılı: iletildi | Action=SendMail | User={User} | Subject={Subject} | BodyLength={BodyLen} | FileIncluded={FileIncluded} | IP={IP}",
                user.Username, sendMailDto.Subject, sendMailDto.Body.Length, savedFilePath != null, ipAddress);

            return Ok(new { success = true, message = "İletinizi aldık, kısa sürede size dönüş sağlanacaktır." });
        }
        [HttpDelete("DeleteMessage")]
        public async Task<IActionResult> DeleteMessage([FromQuery] int messageId)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            if (messageId <= 0)
            {
                Log.Warning("Mesaj silme isteği geçersiz | Action=DeleteMessage | MessageId={MessageId} | User={User} | IP={IP}",
                    messageId, userName, ipAddress);
                return BadRequest(new { success = false, message = "Geçersiz mesaj ID'si." });
            }

            var message = await _context.Messages.FindAsync(messageId);
            if (message == null || User.FindFirstValue(ClaimTypes.NameIdentifier) != message.SenderId.ToString())
            {
                Log.Warning("Mesaj silme başarısız: mesaj bulunamadı | Action=DeleteMessage | MessageId={MessageId} | User={User} | IP={IP}",
                    messageId, userName, ipAddress);
                return NotFound(new { success = false, message = "Mesaj bulunamadı." });
            }

            var receiverId = message.ReceiverId;

            if (!string.IsNullOrWhiteSpace(message.FileUrl) && ValidPath(message.FileUrl))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "Attachments", message.FileUrl);
                if (System.IO.File.Exists(filePath))
                {
                    try
                    {
                        System.IO.File.Delete(filePath);
                        Log.Information("Mesaja bağlı dosya silindi | Action=DeleteMessage | FilePath={Path} | MessageId={MessageId} | User={User} | IP={IP}",
                            message.FileUrl, messageId, userName, ipAddress);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Dosya silme hatası | Action=DeleteMessage | Path={Path} | Error={Error} | User={User} | IP={IP}",
                            message.FileUrl, ex.Message, userName, ipAddress);
                        return BadRequest(new
                        {
                            success = false,
                            message = "Dosya silinirken bir hata oluştu. Lütfen tekrar deneyin."
                        });
                    }
                }
            }

            _context.Messages.Remove(message);
            await _context.SaveChangesAsync();

            Log.Information("Mesaj silindi | Action=DeleteMessage | MessageId={MessageId} | SenderId={SenderId} | ReceiverId={ReceiverId} | FileIncluded={FileStatus} | User={User} | IP={IP}",
                messageId, message.SenderId, message.ReceiverId, message.FileUrl != null, userName, ipAddress);

            {
                await _hubContext.Clients.User(receiverId.ToString()).SendAsync("ReceiveDeletedMessage", messageId);
                Log.Debug("SignalR bildirimi gönderildi | Action=DeleteMessage | ReceiverId={ReceiverId} | MessageId={MessageId} | IP={IP}",
                    receiverId, messageId, ipAddress);
            }

            return Ok(new { success = true, message = "Mesaj silindi." });
        }

        [HttpPut("UpdateMessage")]
        public async Task<IActionResult> UpdateMessage([FromBody] UpdateMessageDto updateMessageDto)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userName = User.Identity?.Name ?? "anonymous";

            if (updateMessageDto.MessageId <= 0 || string.IsNullOrWhiteSpace(updateMessageDto.Text))
            {
                Log.Warning("Mesaj güncelleme isteği geçersiz | Action=UpdateMessage | MessageId={MessageId} | IP={IP} | User={User}",
                    updateMessageDto.MessageId, ipAddress, userName);
                return BadRequest(new { success = false, message = "Geçersiz mesaj verisi." });
            }

            var message = await _context.Messages.FindAsync(updateMessageDto.MessageId);
            if (message == null || User.FindFirstValue(ClaimTypes.NameIdentifier) != message.SenderId.ToString())
            {
                Log.Warning("Mesaj güncelleme başarısız: mesaj bulunamadı | Action=UpdateMessage | MessageId={MessageId} | IP={IP} | User={User}",
                    updateMessageDto.MessageId, ipAddress, userName);
                return NotFound(new { success = false, message = "Mesaj bulunamadı." });
            }

            var oldText = message.Text;
            message.Text = updateMessageDto.Text;
            message.SendTime = DateTime.UtcNow;

            _context.Messages.Update(message);
            await _context.SaveChangesAsync();

            Log.Information("Mesaj güncellendi | Action=UpdateMessage | MessageId={MessageId} | SenderId={SenderId} | ReceiverId={ReceiverId} | OldTextLength={OldLength} | NewTextLength={NewLength} | IP={IP} | User={User}",
                message.MessageId, message.SenderId, message.ReceiverId, oldText?.Length ?? 0, updateMessageDto.Text.Length, ipAddress, userName);

            var receiverId = message.ReceiverId;

            {
                await _hubContext.Clients.User(receiverId.ToString()).SendAsync("ReceiveUpdatedMessage", new
                {
                    messageId = message.MessageId,
                    text = message.Text,
                    sendTime = message.SendTime.ToString("o")
                });

                Log.Debug("SignalR ile mesaj güncellemesi bildirildi | Action=UpdateMessage | MessageId={MessageId} | ReceiverId={ReceiverId} | IP={IP}",
                    message.MessageId, receiverId, ipAddress);
            }

            return Ok(new { success = true, message = "Mesaj güncellendi." });
        }

    }
}
