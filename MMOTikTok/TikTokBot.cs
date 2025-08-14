using MMOTikTok.Helpers;
using MMOTikTok.Pages;
using OpenQA.Selenium;
using System;

namespace MMOTikTok
{
    public class TikTokBot : IDisposable
    {
        private readonly IWebDriver _driver;
        private readonly RegisterPage _registerPage;

        public TikTokBot(bool headless = false)
        {
            _driver = SeleniumHelper.CreateChromeDriver(headless);
            _registerPage = new RegisterPage(_driver);
        }

        /// <summary>Đăng ký tài khoản email -> detect popup/captcha -> lấy OTP từ email (IMAP) nếu cần</summary>
        public bool RegisterWithEmail(
            string email,
            string emailPassword,           // để đọc hộp thư (IMAP) - nếu dùng MailKit
            string imapHost,
            int imapPort,
            bool imapSsl,
            string password,
            string displayName,
            int otpWaitSeconds = 60)
        {
            try
            {
                Logger.Info("Open register page");
                _registerPage.Open();

                Logger.Info("Fill sign up form");
                _registerPage.FillSignUpForm(email, password, displayName);

                Logger.Info("Click send OTP / submit");
                _registerPage.ClickSendOtp();

                // ngắn: chờ 1-3s để UI phản hồi
                System.Threading.Thread.Sleep(2000);

                if (_registerPage.IsPopupPresent())
                {
                    Logger.Info("Popup detected on registration page.");
                    // bạn có thể thêm logic đóng popup nếu muốn
                }

                if (_registerPage.IsCaptchaPresent())
                {
                    Logger.Info("Captcha detected - manual intervention or OCR required.");
                    // fallback: return false so caller can decide
                    return false;
                }

                // Nếu trang chuyển sang form nhập OTP
                if (_registerPage.IsOtpEntryPresent())
                {
                    Logger.Info("OTP entry detected. Waiting for OTP email...");

                    string? otp = null;
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    while (sw.Elapsed.TotalSeconds < otpWaitSeconds)
                    {
                        otp = EmailHelper.GetLatestOtpImap(imapHost, imapPort, imapSsl, email, emailPassword, lookbackMinutes: 10);
                        if (!string.IsNullOrEmpty(otp))
                        {
                            Logger.Info($"OTP found: {otp}");
                            _registerPage.EnterOtp(otp);
                            return true; // assume success
                        }
                        System.Threading.Thread.Sleep(3000);
                    }

                    Logger.Error("OTP not found within timeout");
                    return false;
                }

                // nếu không có OTP step, assume success
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error($"Register failed: {ex.Message}");
                return false;
            }
        }

        public void Dispose()
        {
            try { _driver.Quit(); } catch { }
        }
    }
}