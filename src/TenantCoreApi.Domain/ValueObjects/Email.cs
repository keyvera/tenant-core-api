namespace TenantCoreApi.Domain.ValueObjects;

/// <summary>
/// Email value object for type-safe email handling.
/// </summary>
public record Email
{
    public string Value { get; init; }
    
    private Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Email cannot be null or empty", nameof(value));
        
        if (!IsValidEmail(value))
            throw new ArgumentException("Invalid email format", nameof(value));
        
        Value = value.ToLowerInvariant();
    }
    
    public static Email Create(string email) => new(email);
    
    public static implicit operator string(Email email) => email.Value;
    
    public static implicit operator Email(string email) => new(email);
    
    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
    
    public override string ToString() => Value;
}
