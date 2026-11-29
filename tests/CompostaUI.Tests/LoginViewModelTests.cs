using Composta.Models;
using Composta.Services;
using Composta.ViewModels;

namespace Composta.UITests
{
    public class LoginViewModelTests
    {
        [Fact]
        public async Task Login_WithCredentials_NormalizesEmailAndNavigates()
        {
            FakeSession session = new FakeSession();
            LoginViewModel vm = new LoginViewModel(session);
            vm.Email = "  NABIL@Composta.ID ";
            vm.Password = "composta123";
            bool navigated = false;
            vm.LoginSucceeded += () => navigated = true;

            await vm.LoginCommand.ExecuteAsync(null);

            Assert.True(navigated);
            Assert.Equal("nabil@composta.id", session.LoggedInEmail);
            Assert.Equal("composta123", session.LastPassword);
            Assert.Empty(vm.Password);
            Assert.False(vm.HasError);
        }

        [Theory]
        [InlineData("", "composta123")]
        [InlineData("nabil@composta.id", "")]
        [InlineData("   ", "")]
        public async Task Login_EmptyField_ShowsErrorWithoutCallingDatabase(string email, string password)
        {
            FakeSession session = new FakeSession();
            LoginViewModel vm = new LoginViewModel(session);
            vm.Email = email;
            vm.Password = password;

            await vm.LoginCommand.ExecuteAsync(null);

            Assert.Contains("wajib diisi", vm.ErrorMessage);
            Assert.Equal(0, session.LoginCalls);
        }

        [Fact]
        public async Task Login_WrongPassword_ShowsCredentialErrorAndStays()
        {
            FakeSession session = new FakeSession
            {
                LoginFailure = new UnauthorizedAccessException(AppData.InvalidCredentialsMessage)
            };
            LoginViewModel vm = new LoginViewModel(session);
            vm.Email = "nabil@composta.id";
            vm.Password = "salah123";
            bool navigated = false;
            vm.LoginSucceeded += () => navigated = true;

            await vm.LoginCommand.ExecuteAsync(null);

            Assert.False(navigated);
            Assert.Equal("Email atau password salah.", vm.ErrorMessage);
            Assert.True(vm.LoginCommand.CanExecute(null));
        }

        [Theory]
        [InlineData("", "a@example.com", "rahasia123", "rahasia123", "Nama wajib")]
        [InlineData("Nayla", "invalid", "rahasia123", "rahasia123", "Format email")]
        [InlineData("Nayla", "a@example.com", "", "", "Password wajib")]
        [InlineData("Nayla", "a@example.com", "pendek", "pendek", "minimal 8")]
        [InlineData("Nayla", "a@example.com", "rahasia123", "rahasia124", "tidak sama")]
        public async Task InvalidRegistration_ShowsErrorWithoutWriting(
            string name, string email, string password, string confirmation, string expected)
        {
            FakeSession session = new FakeSession();
            LoginViewModel vm = new LoginViewModel(session);
            vm.ShowRegisterCommand.Execute(null);
            vm.Name = name;
            vm.Email = email;
            vm.Password = password;
            vm.ConfirmPassword = confirmation;

            await vm.RegisterCommand.ExecuteAsync(null);

            Assert.Contains(expected, vm.ErrorMessage);
            Assert.Equal(0, session.RegisterCalls);
            Assert.Equal(0, session.LoginCalls);
        }

        [Fact]
        public async Task Register_NormalizesInputAndLogsInNewAccount()
        {
            FakeSession session = new FakeSession();
            LoginViewModel vm = new LoginViewModel(session);
            vm.ShowRegisterCommand.Execute(null);
            vm.Name = "  Nayla  ";
            vm.Email = "  NAYLA@Example.COM  ";
            vm.Password = "rahasia123";
            vm.ConfirmPassword = "rahasia123";
            bool navigated = false;
            vm.LoginSucceeded += () => navigated = true;

            await vm.RegisterCommand.ExecuteAsync(null);

            Assert.True(navigated);
            Assert.Equal("Nayla", session.RegisteredName);
            Assert.Equal("nayla@example.com", session.LoggedInEmail);
            Assert.Equal("rahasia123", session.LastPassword);
            Assert.Empty(vm.Name);
            Assert.Empty(vm.Password);
            Assert.Empty(vm.ConfirmPassword);
        }

        [Fact]
        public async Task DuplicateEmail_ShowsErrorAndStaysOnRegisterView()
        {
            FakeSession session = new FakeSession
            {
                RegisterFailure = new InvalidOperationException("Email sudah terdaftar.")
            };
            LoginViewModel vm = new LoginViewModel(session);
            vm.ShowRegisterCommand.Execute(null);
            vm.Name = "Nayla";
            vm.Email = "nayla@example.com";
            vm.Password = "rahasia123";
            vm.ConfirmPassword = "rahasia123";
            bool navigated = false;
            vm.LoginSucceeded += () => navigated = true;

            await vm.RegisterCommand.ExecuteAsync(null);

            Assert.Contains("sudah terdaftar", vm.ErrorMessage);
            Assert.False(navigated);
            Assert.True(vm.IsRegisterView);
            Assert.Equal(0, session.LoginCalls);
        }

        [Fact]
        public async Task Register_LoginFailureAfterSave_ReturnsToLoginWithEmailFilled()
        {
            FakeSession session = new FakeSession { LoginFailure = new TimeoutException() };
            LoginViewModel vm = new LoginViewModel(session);
            vm.ShowRegisterCommand.Execute(null);
            vm.Name = "Nayla";
            vm.Email = "nayla@example.com";
            vm.Password = "rahasia123";
            vm.ConfirmPassword = "rahasia123";
            bool navigated = false;
            vm.LoginSucceeded += () => navigated = true;

            await vm.RegisterCommand.ExecuteAsync(null);

            Assert.False(navigated);
            Assert.True(vm.HasError);
            Assert.True(vm.HasNotice);
            Assert.True(vm.IsLoginView);
            Assert.Equal("nayla@example.com", vm.Email);

            session.LoginFailure = null;
            vm.Password = "rahasia123";
            await vm.LoginCommand.ExecuteAsync(null);

            Assert.True(navigated);
            Assert.Equal(1, session.RegisterCalls);
            Assert.Equal(2, session.LoginCalls);
        }

        [Fact]
        public void SwitchingViews_ClearsPasswordsAndErrors()
        {
            LoginViewModel vm = new LoginViewModel(new FakeSession());
            vm.Password = "rahasia123";
            vm.ErrorMessage = "x";

            vm.ShowRegisterCommand.Execute(null);
            Assert.True(vm.IsRegisterView);
            Assert.Empty(vm.Password);
            Assert.False(vm.HasError);

            vm.ConfirmPassword = "rahasia123";
            vm.ShowLoginCommand.Execute(null);
            Assert.True(vm.IsLoginView);
            Assert.Empty(vm.ConfirmPassword);
        }

        [Fact]
        public async Task BusyLogin_DisablesActionsAndClosedWindowCannotNavigate()
        {
            TaskCompletionSource completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            FakeSession session = new FakeSession { PendingLogin = completion.Task };
            LoginViewModel vm = new LoginViewModel(session);
            vm.Email = "nayla@example.com";
            vm.Password = "rahasia123";
            bool navigated = false;
            vm.LoginSucceeded += () => navigated = true;

            Task login = vm.LoginCommand.ExecuteAsync(null);
            Assert.True(vm.IsBusy);
            Assert.False(vm.LoginCommand.CanExecute(null));
            Assert.False(vm.RegisterCommand.CanExecute(null));

            vm.Deactivate();
            completion.SetResult();
            await login;
            Assert.False(navigated);
            Assert.False(vm.IsBusy);
            Assert.False(vm.LoginCommand.CanExecute(null));
        }

        private sealed class FakeSession : IUserSessionService
        {
            public Exception? RegisterFailure { get; set; }
            public Exception? LoginFailure { get; set; }
            public Task? PendingLogin { get; set; }
            public int RegisterCalls { get; private set; }
            public int LoginCalls { get; private set; }
            public string? RegisteredName { get; private set; }
            public string? LoggedInEmail { get; private set; }
            public string? LastPassword { get; private set; }

            public Task<User> RegisterUserAsync(string name, string email, string password)
            {
                RegisterCalls++;
                if (RegisterFailure != null) return Task.FromException<User>(RegisterFailure);
                RegisteredName = name;
                return Task.FromResult(new User(name, email));
            }

            public async Task LoginAsync(string email, string password)
            {
                LoginCalls++;
                if (PendingLogin != null) await PendingLogin;
                if (LoginFailure != null) throw LoginFailure;
                LoggedInEmail = email;
                LastPassword = password;
            }

            public void Logout() => LoggedInEmail = null;
        }
    }
}
