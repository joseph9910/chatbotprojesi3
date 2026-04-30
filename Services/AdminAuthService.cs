namespace chatbot_proje.Services
{
    public interface IAdminAuthService
    {
        bool Validate(string? username, string? password);
    }

    public class AdminAuthService : IAdminAuthService
    {
        private readonly string _username;
        private readonly string _password;

        public AdminAuthService(IConfiguration configuration)
        {
            _username = configuration["Admin:Username"] ?? "admin";
            _password = configuration["Admin:Password"] ?? "admin123";
        }

        public bool Validate(string? username, string? password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return false;
            }

            return string.Equals(username.Trim(), _username, StringComparison.Ordinal) &&
                   string.Equals(password, _password, StringComparison.Ordinal);
        }
    }
}
