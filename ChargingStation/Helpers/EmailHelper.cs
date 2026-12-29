using MailKit.Net.Smtp;
using MimeKit;
using MailKit.Security;
using Microsoft.Extensions.Configuration;

namespace ChargingStation.Helpers
{
    public class EmailHelper
    {
        private readonly IConfiguration _config;

        public EmailHelper(IConfiguration config)
        {
            _config = config;
        }

        public void SendEmail(string targetEmail, string subject, string title, string messageBody, string code = "")
        {
            // A missing setting (e.g. the password not set on the server) fails here with a clear message
            string Setting(string key) => _config[$"EmailSettings:{key}"] is { Length: > 0 } value
                ? value
                : throw new InvalidOperationException($"EmailSettings:{key} is missing");

            var smtpHost = Setting("SmtpHost");
            var smtpPort = int.Parse(Setting("SmtpPort"));
            var senderEmail = Setting("SenderEmail");
            var senderPassword = Setting("SenderPassword");
            var senderName = _config["EmailSettings:SenderName"];

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(senderName, senderEmail));
            message.To.Add(new MailboxAddress("", targetEmail));
            message.Subject = subject;

            string htmlBody = $@"
                <div dir='rtl' style='background: #F5F3EE; padding: 32px 16px; font-family: Tahoma, Arial, sans-serif;'>
                    <div style='max-width: 480px; margin: 0 auto; background: #FFFFFF; border: 1px solid #E3DFD5; border-radius: 16px; padding: 28px 24px; text-align: center; color: #0F1D19;'>
                        <div style='font-size: 22px; font-weight: bold; color: #0E7A55; margin-bottom: 20px;'>&#9889; شحنة</div>
                        <h2 style='margin: 0 0 8px; font-size: 20px; color: #0F1D19;'>{title}</h2>
                        <p style='margin: 0 0 20px; color: #5E6B66; font-size: 15px;'>{messageBody}</p>
                        {(string.IsNullOrEmpty(code) ? "" : $"<div dir='ltr' style='background: #E2F1EA; color: #0A5F42; border-radius: 12px; font-size: 32px; font-weight: bold; letter-spacing: 8px; padding: 14px; margin-bottom: 20px;'>{code}</div>")}
                        <p style='margin: 0; color: #5E6B66; font-size: 13px;'>إذا لم تطلب هذا الإجراء، يرجى تجاهل الرسالة.</p>
                    </div>
                </div>";

            message.Body = new TextPart("html") { Text = htmlBody };

            using (var client = new SmtpClient())
            {
                // Port 465 = SslOnConnect (Gmail and Hostinger)
                client.Connect(smtpHost, smtpPort, SecureSocketOptions.SslOnConnect);
                client.Authenticate(senderEmail, senderPassword);
                client.Send(message);
                client.Disconnect(true);
            }
        }
    }
}