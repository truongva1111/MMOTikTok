using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace MMOTikTok.Helpers
{
    public static class SeleniumHelper
    {
        public static IWebDriver CreateChromeDriver(bool headless = false)
        {
            var options = new ChromeOptions();
            if (headless) options.AddArgument("--headless=new");
            options.AddArgument("--start-maximized");
            options.AddArgument("--disable-blink-features=AutomationControlled");
            options.AddArgument("--disable-infobars");
            // thêm nếu muốn:
            // options.AddArgument("--user-data-dir=/path/to/profile");
            var driver = new ChromeDriver(options);
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
            return driver;
        }
    }
}