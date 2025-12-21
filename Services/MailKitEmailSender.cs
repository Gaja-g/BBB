using BBB.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Utils;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BBB.Services
{
    public class MailKitEmailSender : IEmailSender
    {
        private readonly EmailSettings _options;

        public MailKitEmailSender(IOptions<EmailSettings> options)
        {
            _options = options.Value;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            var message = new MimeMessage();

            var fromAddress = !string.IsNullOrWhiteSpace(_options.Username) ? _options.Username : _options.FromEmail;
            var fromName = string.IsNullOrWhiteSpace(_options.FromName) ? fromAddress : _options.FromName;

            message.Sender = MailboxAddress.Parse(fromAddress);
            message.From.Add(new MailboxAddress(fromName, fromAddress));

            if (!string.IsNullOrWhiteSpace(_options.FromEmail) &&
                !string.Equals(fromAddress, _options.FromEmail, StringComparison.OrdinalIgnoreCase))
            {
                message.ReplyTo.Add(new MailboxAddress(_options.FromName, _options.FromEmail));
            }

            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;

            var plain = Regex.Replace(htmlBody ?? string.Empty, "<[^>]+>", string.Empty);
            var builder = new BodyBuilder
            {
                HtmlBody = htmlBody,
                TextBody = plain
            };
            message.Body = builder.ToMessageBody();

            var domain = "localhost";
            if (!string.IsNullOrWhiteSpace(fromAddress) && fromAddress.Contains('@'))
                domain = fromAddress.Split('@', 2)[1];
            message.MessageId = MimeUtils.GenerateMessageId(domain);

            using var client = new SmtpClient();

            SecureSocketOptions secure;
            if (_options.UseSsl)
                secure = _options.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            else
                secure = SecureSocketOptions.Auto;

            await client.ConnectAsync(_options.Host, _options.Port, secure).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(_options.Username))
            {
                await client.AuthenticateAsync(_options.Username, _options.Password).ConfigureAwait(false);
            }

            await client.SendAsync(message).ConfigureAwait(false);
            await client.DisconnectAsync(true).ConfigureAwait(false);
        }
    }
}