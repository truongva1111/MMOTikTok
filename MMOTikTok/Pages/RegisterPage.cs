using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace MMOTikTok.Pages
{
    public class RegisterPage : BasePage
    {
        private readonly WebDriverWait _wait;

        public RegisterPage(IWebDriver driver) : base(driver)
        {
            _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(15));
        }

        public void Open()
        {
            Driver.Navigate().GoToUrl("https://www.tiktok.com/signup");
        }

        // Example: detect iframe captcha
        public bool IsCaptchaPresent()
        {
            try
            {
                return Driver.FindElements(By.CssSelector("iframe[src*='captcha'], iframe[src*='recaptcha']")).Count > 0
                    || Driver.FindElements(By.CssSelector("img[src*='captcha']")).Count > 0;
            }
            catch { return false; }
        }

        // Detect modal popup by common modal selectors; update accordingly
        public bool IsPopupPresent()
        {
            try
            {
                return Driver.FindElements(By.CssSelector(".modal, .popup, .dialog")).Count > 0;
            }
            catch { return false; }
        }

        // Fill basic signup form (placeholders -> update selectors)
        public void FillSignUpForm(string email, string password, string displayName)
        {
            // NOTE: these selectors are placeholders - inspect actual TikTok fields
            var emailInput = _wait.Until(d => d.FindElement(By.CssSelector("input[name='email'], input[placeholder*='email']")));
            emailInput.Clear();
            emailInput.SendKeys(email);

            var passwordInput = Driver.FindElement(By.CssSelector("input[name='password']"));
            passwordInput.Clear();
            passwordInput.SendKeys(password);

            var nameInput = Driver.FindElement(By.CssSelector("input[name='name'], input[name='displayName'], input[placeholder*='name']"));
            nameInput.Clear();
            nameInput.SendKeys(displayName);
        }

        public void ClickSendOtp()
        {
            // placeholder selector
            var btn = Driver.FindElement(By.CssSelector("button[type='submit'], button:contains('Send code')"));
            btn.Click();
        }

        public bool IsOtpEntryPresent()
        {
            return Driver.FindElements(By.CssSelector("input[name='otp'], input.otp")).Count > 0;
        }

        public void EnterOtp(string code)
        {
            var otpInput = _wait.Until(d => d.FindElement(By.CssSelector("input[name='otp'], input.otp")));
            otpInput.Clear();
            otpInput.SendKeys(code);
            // submit if needed
            var submit = Driver.FindElement(By.CssSelector("button[type='submit']"));
            submit.Click();
        }
    }
}