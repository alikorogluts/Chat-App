using chatApi.Data;
using MailKit.Net.Smtp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System.Security.Cryptography;

namespace chatApi.Service.UserServices
{
    public class AccountService : IService
    {
        private readonly IConfiguration _configuration;
        private readonly ChatDbContext _context;

        public AccountService(IConfiguration configration, ChatDbContext context)
        {
            _configuration = configration;
            _context = context;
        }

        public async Task<(bool Success,string Message)> SendEmailAsync(string toEmail, string subject, string body)
        {

            try
            {

                var senderEmail = _configuration["Email:SenderEmail"];
                var senderName = _configuration["Email:SenderName"];
                var smtpServer = _configuration["Email:SmtpServer"];
                var smtpPort = _configuration.GetValue<int>("Email:SmtpPort", 587);
                var smtpPassword = _configuration["Email:SmtpPassword"];

                if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(smtpServer) ||
                    string.IsNullOrWhiteSpace(smtpPassword)) return (false, "SMTP ayarları eksik.");
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(senderName, senderEmail));
                message.To.Add(new MailboxAddress("Kullanıcı", toEmail));
                message.Subject = subject;

                message.Body = new TextPart("plain")
                {
                    Text = body

                };

                using var client = new SmtpClient();
                await client.ConnectAsync(smtpServer, smtpPort, smtpPort == 465 ? MailKit.Security.SecureSocketOptions.SslOnConnect : MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(senderEmail, smtpPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                return (true,"Epostaya  başarılı bir şekilde gönderildi");
            }
            catch (Exception)
            {
                return (false, "Epostaya gönderilerken bir hata ile karşılaşıldı");

            }
        }

    }
}
