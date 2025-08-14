using OpenQA.Selenium;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Tesseract;

namespace MMOTikTok.Helpers
{
    public static class CaptchaDetector
    {
        private static readonly string[] CaptchaSelectors = new[]
        {
            "iframe[src*='captcha']",
            "iframe[src*='recaptcha']",
            "iframe[src*='hcaptcha']",
            "img[src*='captcha']",
            "img.captcha",
            "[class*='captcha']",
            "[id*='captcha']"
        };

        /// <summary>
        /// Detects presence of captcha elements on the page
        /// </summary>
        /// <param name="driver">WebDriver instance</param>
        /// <returns>True if captcha is detected</returns>
        public static bool IsCaptchaPresent(IWebDriver? driver)
        {
            if (driver == null) return false;

            try
            {
                // Use a single query with multiple selectors for better performance
                var selector = string.Join(", ", CaptchaSelectors);
                var captchaElements = driver.FindElements(By.CssSelector(selector));

                return captchaElements.Any(element =>
                {
                    try
                    {
                        return element.Displayed && element.Enabled;
                    }
                    catch
                    {
                        return false;
                    }
                });
            }
            catch (Exception ex)
            {
                // Log the exception if needed
                Console.WriteLine($"Error detecting captcha: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Solves image-based captcha using OCR (Windows only)
        /// </summary>
        /// <param name="driver">WebDriver instance</param>
        /// <param name="captchaElement">Captcha image element</param>
        /// <param name="tessdataPath">Path to tessdata directory</param>
        /// <param name="language">OCR language (default: eng)</param>
        /// <param name="debugSave">Save debug image (default: false)</param>
        /// <returns>Extracted text from captcha</returns>
        public static string SolveImageCaptcha(
            IWebDriver? driver,
            IWebElement? captchaElement,
            string tessdataPath = "./tessdata",
            string language = "eng",
            bool debugSave = false)
        {
            if (driver == null || captchaElement == null)
                return string.Empty;

            // Check if running on supported platform
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Console.WriteLine("Image captcha solving is only supported on Windows platform.");
                return string.Empty;
            }

            try
            {
                // Get screenshot and element bounds
                var screenshot = ((ITakesScreenshot)driver).GetScreenshot();
                var elementBounds = GetElementBounds(captchaElement);

                if (elementBounds.IsEmpty)
                    return string.Empty;

                // Process the captcha image
                var captchaImageNullable = ExtractCaptchaImage(screenshot.AsByteArray, elementBounds);

                if (captchaImageNullable == null)
                    return string.Empty;

                using (var captchaImage = captchaImageNullable)
                {
                    // Apply image preprocessing for better OCR
                    using var processedImage = PreprocessImage(captchaImage);

                    // Save debug image if requested
                    if (debugSave)
                    {
                        SaveDebugImage(processedImage, "captcha_debug.png");
                    }

                    // Perform OCR
                    return PerformOCR(processedImage, tessdataPath, language);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error solving captcha: {ex.Message}");
                return string.Empty;
            }
        }

        private static Rectangle GetElementBounds(IWebElement element)
        {
            try
            {
                var location = element.Location;
                var size = element.Size;

                // Validate bounds
                if (size.Width <= 0 || size.Height <= 0)
                    return Rectangle.Empty;

                return new Rectangle(location.X, location.Y, size.Width, size.Height);
            }
            catch
            {
                return Rectangle.Empty;
            }
        }

        private static Bitmap? ExtractCaptchaImage(byte[] screenshotData, Rectangle bounds)
        {
            try
            {
                using var stream = new MemoryStream(screenshotData);
                using var fullImage = new Bitmap(stream);

                // Ensure bounds are within image
                var clampedBounds = Rectangle.Intersect(bounds,
                    new Rectangle(0, 0, fullImage.Width, fullImage.Height));

                if (clampedBounds.IsEmpty)
                    return null;

                // Cross-platform compatible image extraction using Graphics.DrawImage
                var croppedImage = new Bitmap(clampedBounds.Width, clampedBounds.Height, fullImage.PixelFormat);
                using (var graphics = Graphics.FromImage(croppedImage))
                {
                    // Set high quality rendering
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                    graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;

                    // Draw the cropped portion
                    graphics.DrawImage(fullImage,
                        new Rectangle(0, 0, clampedBounds.Width, clampedBounds.Height),
                        clampedBounds,
                        GraphicsUnit.Pixel);
                }

                return croppedImage;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error extracting captcha image: {ex.Message}");
                return null;
            }
        }

        private static Bitmap PreprocessImage(Bitmap original)
        {
            try
            {
                // Calculate optimal scaling for OCR (minimum 200px width)
                var scale = Math.Max(1.0f, 200f / original.Width);
                var newWidth = (int)(original.Width * scale);
                var newHeight = (int)(original.Height * scale);

                // Create processed image
                var processed = new Bitmap(newWidth, newHeight, PixelFormat.Format24bppRgb);

                using (var graphics = Graphics.FromImage(processed))
                {
                    // High-quality scaling settings
                    graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                    graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                    graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;

                    // Scale the image
                    graphics.DrawImage(original, 0, 0, newWidth, newHeight);
                }

                return processed;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error preprocessing image: {ex.Message}");
                // Return copy of original if preprocessing fails
                var backup = new Bitmap(original.Width, original.Height, original.PixelFormat);
                using (var graphics = Graphics.FromImage(backup))
                {
                    graphics.DrawImage(original, 0, 0);
                }
                return backup;
            }
        }

        private static string PerformOCR(Bitmap image, string tessdataPath, string language)
        {
            try
            {
                // Validate tessdata path
                if (!Directory.Exists(tessdataPath))
                {
                    Console.WriteLine($"Tessdata directory not found: {tessdataPath}");
                    return string.Empty;
                }

                using var engine = new TesseractEngine(tessdataPath, language, EngineMode.Default);

                // Configure OCR for captcha-like text
                engine.SetVariable("tessedit_char_whitelist", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789");
                engine.SetVariable("classify_bln_numeric_mode", "0");
                engine.SetVariable("tessedit_pageseg_mode", "8"); // Single word mode

                using var stream = new MemoryStream();
                image.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                stream.Position = 0;

                using var pix = Pix.LoadFromMemory(stream.ToArray());
                using var page = engine.Process(pix);

                var text = page.GetText()?.Trim();
                var confidence = page.GetMeanConfidence();

                // Log confidence for debugging
                Console.WriteLine($"OCR Confidence: {confidence:F2}% - Result: '{text}'");

                // Return result only if confidence is reasonable
                return confidence > 30 ? (text ?? string.Empty) : string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"OCR Error: {ex.Message}");
                return string.Empty;
            }
        }

        private static void SaveDebugImage(Bitmap image, string filename)
        {
            try
            {
                var debugDir = Path.Combine(Path.GetTempPath(), "CaptchaDebug");
                Directory.CreateDirectory(debugDir);

                var debugPath = Path.Combine(debugDir, $"{DateTime.Now:yyyyMMdd_HHmmss}_{filename}");
                image.Save(debugPath, System.Drawing.Imaging.ImageFormat.Png);
                Console.WriteLine($"Debug image saved: {debugPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to save debug image: {ex.Message}");
            }
        }

        /// <summary>
        /// Waits for captcha to disappear or timeout
        /// </summary>
        /// <param name="driver">WebDriver instance</param>
        /// <param name="timeoutSeconds">Timeout in seconds</param>
        /// <returns>True if captcha disappeared within timeout</returns>
        public static bool WaitForCaptchaDisappear(IWebDriver? driver, int timeoutSeconds = 30)
        {
            if (driver == null) return false;

            var endTime = DateTime.Now.AddSeconds(timeoutSeconds);

            while (DateTime.Now < endTime)
            {
                if (!IsCaptchaPresent(driver))
                    return true;

                System.Threading.Thread.Sleep(500);
            }

            return false;
        }

        /// <summary>
        /// Gets the base64 encoded image data for manual solving or API calls
        /// </summary>
        /// <param name="driver">WebDriver instance</param>
        /// <param name="captchaElement">Captcha image element</param>
        /// <returns>Base64 encoded image or empty string</returns>
        public static string GetCaptchaImageBase64(IWebDriver? driver, IWebElement? captchaElement)
        {
            if (driver == null || captchaElement == null)
                return string.Empty;

            try
            {
                var screenshot = ((ITakesScreenshot)driver).GetScreenshot();
                var elementBounds = GetElementBounds(captchaElement);

                if (elementBounds.IsEmpty)
                    return string.Empty;

                using var captchaImage = ExtractCaptchaImage(screenshot.AsByteArray, elementBounds);
                if (captchaImage == null)
                    return string.Empty;

                using var stream = new MemoryStream();
                captchaImage.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                return Convert.ToBase64String(stream.ToArray());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting captcha image: {ex.Message}");
                return string.Empty;
            }
        }
    }
}