// UserCredential.cs placeholder
namespace ShopBot.Models;

public class UserCredential
{
    public string Platform { get; set; } = string.Empty;
    public string Email    { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? SessionCookies { get; set; }
    public DateTime? CookieExpiry  { get; set; }
}

public class CredentialStore
{
    public List<UserCredential> Credentials { get; set; } = new();
}