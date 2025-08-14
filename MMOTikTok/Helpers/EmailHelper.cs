using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using System.Text.RegularExpressions;

namespace MMOTikTok.Helpers
{
    public static class EmailHelper
    {
        // Lấy OTP gần nhất trong vài phút gần đây, với regex tìm 4-8 chữ số (tuỳ OTP)
        public static string? GetLatestOtpImap(string imapHost, int imapPort, bool useSsl, string email, string password, int lookbackMinutes = 10)
        {
            try
            {
                using var client = new ImapClient();
                client.Connect(imapHost, imapPort, useSsl);
                client.Authenticate(email, password);

                var inbox = client.Inbox;
                inbox.Open(FolderAccess.ReadOnly);

                var since = DateTime.UtcNow.AddMinutes(-lookbackMinutes);
                var query = SearchQuery.DeliveredAfter(since);
                var uids = inbox.Search(query);

                for (int i = uids.Count - 1; i >= 0; i--)
                {
                    var msg = inbox.GetMessage(uids[i]);
                    var body = (msg.TextBody ?? msg.HtmlBody ?? string.Empty);
                    var otp = ExtractOtpFromText(body);
                    if (!string.IsNullOrEmpty(otp))
                    {
                        client.Disconnect(true);
                        return otp;
                    }
                }

                client.Disconnect(true);
            }
            catch (Exception ex)
            {
                Logger.Error($"EmailHelper error: {ex.Message}");
            }

            return null;
        }

        private static string? ExtractOtpFromText(string text)
        {
            // tìm 4-8 chữ số liên tiếp, tuỳ dịch vụ OTP thường 4-6
            var m = Regex.Match(text, @"\b\d{4,8}\b");
            return m.Success ? m.Value : null;
        }
    }
}