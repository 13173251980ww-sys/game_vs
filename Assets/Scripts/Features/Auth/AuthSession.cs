
public static class AuthSession
{
    public static string Username { get; private set; } = "";
    public static string AccessToken { get; private set; } = "";
    
    public static void Set(LoginResponse response)
    {
        Username = response.username;
        AccessToken = response.accessToken;
    }

    public static void Clear()
    {
        Username = "";
        AccessToken = "";
    }
}
