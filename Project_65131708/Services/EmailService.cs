using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;

namespace Project_65131708.Services
{
    public class EmailService
    {
        private readonly string _smtpHost;
        private readonly int _smtpPort;
        private readonly string _smtpEmail;
        private readonly string _smtpPassword;
        private readonly bool _enableSSL;

        public EmailService()
        {
            _smtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
            _smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
            _smtpEmail = ConfigurationManager.AppSettings["SmtpEmail"] ?? "";
            _smtpPassword = ConfigurationManager.AppSettings["SmtpPassword"] ?? "";
            _enableSSL = bool.Parse(ConfigurationManager.AppSettings["SmtpEnableSSL"] ?? "true");
        }

        public bool SendEmail(string toEmail, string subject, string body)
        {
            try
            {
                if (string.IsNullOrEmpty(_smtpEmail) || string.IsNullOrEmpty(_smtpPassword))
                {
                    System.Diagnostics.Debug.WriteLine("SMTP credentials not configured");
                    return false;
                }

                using (var client = new SmtpClient(_smtpHost, _smtpPort))
                {
                    client.EnableSsl = _enableSSL;
                    client.Credentials = new NetworkCredential(_smtpEmail, _smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(_smtpEmail, "Đông Dương Shop"),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };

                    mailMessage.To.Add(toEmail);

                    client.Send(mailMessage);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Email send error: {ex.Message}");
                return false;
            }
        }
    }
}
