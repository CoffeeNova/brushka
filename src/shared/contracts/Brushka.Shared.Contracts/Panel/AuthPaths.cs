namespace Brushka.Shared.Contracts.Panel;

public static class AuthPaths
{
    public const string Prefix = "/auth";
    public const string Login = $"{Prefix}/login";
    public const string Register = $"{Prefix}/register";
    public const string User = $"{Prefix}/user";
    public const string Logout = $"{Prefix}/logout";
    public const string ReturnUrl = "returnUrl";
}
