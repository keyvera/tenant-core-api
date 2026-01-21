using System.Text.RegularExpressions;

namespace TenantCoreApi.Application.Helpers;

/// <summary>
/// Helper class for sanitizing user inputs to prevent XSS attacks.
/// </summary>
public static class InputSanitizer
{
    // Pattern to match potentially dangerous HTML/script tags
    private static readonly Regex HtmlTagPattern = new Regex(@"<[^>]+>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    // Pattern to match script event handlers (onclick, onerror, etc.)
    private static readonly Regex ScriptEventPattern = new Regex(@"on\w+\s*=", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    // Pattern to match javascript: protocol
    private static readonly Regex JavascriptProtocolPattern = new Regex(@"javascript:", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Sanitizes a string input by removing HTML tags and potentially dangerous content.
    /// </summary>
    /// <param name="input">The input string to sanitize</param>
    /// <returns>Sanitized string with HTML tags and dangerous content removed</returns>
    public static string Sanitize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        // Remove HTML tags
        var sanitized = HtmlTagPattern.Replace(input, string.Empty);
        
        // Remove script event handlers
        sanitized = ScriptEventPattern.Replace(sanitized, string.Empty);
        
        // Remove javascript: protocol
        sanitized = JavascriptProtocolPattern.Replace(sanitized, string.Empty);
        
        // Decode HTML entities and re-encode to prevent double encoding
        sanitized = System.Net.WebUtility.HtmlDecode(sanitized);
        sanitized = System.Net.WebUtility.HtmlEncode(sanitized);
        
        return sanitized.Trim();
    }

    /// <summary>
    /// Sanitizes a string input but allows basic formatting (for descriptions, etc.).
    /// Removes only script tags and dangerous attributes.
    /// </summary>
    /// <param name="input">The input string to sanitize</param>
    /// <returns>Sanitized string with dangerous content removed, or null if input was null</returns>
    public static string? SanitizeAllowBasicFormatting(string? input)
    {
        if (input == null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        // Remove script tags specifically
        var sanitized = Regex.Replace(input, @"<script[^>]*>.*?</script>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        
        // Remove script event handlers
        sanitized = ScriptEventPattern.Replace(sanitized, string.Empty);
        
        // Remove javascript: protocol
        sanitized = JavascriptProtocolPattern.Replace(sanitized, string.Empty);
        
        return sanitized.Trim();
    }
}
