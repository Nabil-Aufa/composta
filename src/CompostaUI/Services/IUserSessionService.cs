using Composta.Models;

namespace Composta.Services
{
    public interface IUserSessionService
    {
        Task<User> RegisterUserAsync(string name, string email, string password);
        Task LoginAsync(string email, string password);
        void Logout();
    }
}
