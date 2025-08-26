using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.IO;

namespace TeknolojeSP.Services
{
    public interface IEmailService
    {
        Task<(bool isSuccess, string message)> SendEmailAsync(string to, string subject, string htmlBody);
        Task<(bool isSuccess, string message)> SendTemplatedEmailAsync(string to, string subject, string dynamicBodyHtml);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;

        public EmailService(IConfiguration configuration, IWebHostEnvironment env)
        {
            _configuration = configuration;
            _env = env;
        }

        public async Task<(bool isSuccess, string message)> SendTemplatedEmailAsync(string to, string subject, string dynamicBodyHtml)
        {
            try
            {
                //string templatePath = Path.Combine(_env.ContentRootPath, "wwwroot", "BaseTemplate.html");
                string templatePath = Path.Combine(_env.WebRootPath, "BaseTemplate.html");

                if (!File.Exists(templatePath))
                    return (false, "Email template not found");

                string layout = await File.ReadAllTextAsync(templatePath);
                string finalHtml = layout.Replace("{{BodyContent}}", dynamicBodyHtml);

                return await SendEmailAsync(to, subject, finalHtml);
            }
            catch (Exception ex)
            {
                return (false, $"Template email failed: {ex.Message}");
            }
        }

        public async Task<(bool isSuccess, string message)> SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                var smtpClient = new SmtpClient(_configuration["EmailSettings:SMTPHost"])
                {
                    Port = Convert.ToInt32(_configuration["EmailSettings:SMTPPort"]),
                    Credentials = new NetworkCredential(
                        _configuration["EmailSettings:FromEmail"],
                        _configuration["EmailSettings:FromEmailPassword"]
                    ),
                    EnableSsl = true,
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(_configuration["EmailSettings:FromEmail"]),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                mailMessage.To.Add(to);
                mailMessage.Bcc.Add(_configuration["EmailSettings:BccEmail"]);

                await smtpClient.SendMailAsync(mailMessage);

                return (true, "Email sent successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to send email: {(ex.InnerException?.Message ?? ex.Message)}");
            }
        }
    }
}
