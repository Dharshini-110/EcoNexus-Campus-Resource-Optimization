using System.Net;
using System.Net.Mail;

namespace CampusResource.API.Services
{
    public class SmtpEmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;

        public SmtpEmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string htmlMessage)
        {
            string host = _configuration["Email:SmtpHost"]
                ?? "smtp.gmail.com";

            int port = _configuration.GetValue<int?>("Email:Port")
                ?? 587;

            string username =
                _configuration["Email:Username"]
                ?? throw new InvalidOperationException(
                    "Email username is not configured.");

            string password =
                _configuration["Email:AppPassword"]
                ?? throw new InvalidOperationException(
                    "Email App Password is not configured.");

            string fromEmail =
                _configuration["Email:From"]
                ?? username;

            using MailMessage mail = new MailMessage();

            mail.From = new MailAddress(fromEmail);

            mail.To.Add(toEmail);

            mail.Subject = subject;

            mail.Body = htmlMessage;

            mail.IsBodyHtml = true;

            using SmtpClient smtp = new SmtpClient(host, port);

            smtp.Credentials = new NetworkCredential(
                username,
                password
            );

            smtp.EnableSsl = true;

            await smtp.SendMailAsync(mail);
        }
    }
}
