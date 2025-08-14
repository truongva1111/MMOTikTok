using OpenQA.Selenium;

namespace MMOTikTok.Helpers
{
    public class PopupDetector
    {
        public static bool IsPopupPresent(IWebDriver driver, string selector)
        {
            try
            {
                return driver.FindElement(By.CssSelector(selector)).Displayed;
            }
            catch (NoSuchElementException)
            {
                return false;
            }
        }

        public static bool IsIframePresent(IWebDriver driver)
        {
            return driver.FindElements(By.TagName("iframe")).Count > 0;
        }
    }
}