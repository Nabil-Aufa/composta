using Composta.Models;

namespace Composta.Services
{
    public class UserSessionService : IUserSessionService
    {
        public Task<User> RegisterUserAsync(string name, string email, string password) =>
            Task.Run(() => AppData.RegisterUser(name, email, password));

        public Task LoginAsync(string email, string password) =>
            Task.Run(() => AppData.LoginWithPassword(email, password));

        public void Logout() => AppData.Logout();
    }
}
