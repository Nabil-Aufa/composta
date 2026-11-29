using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Composta.Services;

namespace Composta.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly IUserSessionService _session;
        private bool _isClosed;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _password = string.Empty;

        [ObservableProperty]
        private string _confirmPassword = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsLoginView))]
        [NotifyPropertyChangedFor(nameof(IsRegisterView))]
        private int _selectedTabIndex;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
        [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
        private bool _isBusy;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasError))]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasNotice))]
        private string _noticeMessage = string.Empty;

        public LoginViewModel(IUserSessionService session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
        }

        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
        public bool HasNotice => !string.IsNullOrEmpty(NoticeMessage);
        public bool IsLoginView => SelectedTabIndex == 0;
        public bool IsRegisterView => SelectedTabIndex == 1;
        public event Action? LoginSucceeded;

        public void Deactivate() => _isClosed = true;

        private bool CanSubmit() => !IsBusy && !_isClosed;

        [RelayCommand(CanExecute = nameof(CanSubmit))]
        private async Task LoginAsync()
        {
            if (!CanSubmit()) return;
            NoticeMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "Email dan password wajib diisi.";
                return;
            }

            string email = UserValidator.NormalizeEmail(Email);
            string password = Password;
            await RunBusyAsync(async () =>
            {
                await _session.LoginAsync(email, password);
                Password = string.Empty;
                if (!_isClosed) LoginSucceeded?.Invoke();
            });
        }

        [RelayCommand(CanExecute = nameof(CanSubmit))]
        private async Task RegisterAsync()
        {
            if (!CanSubmit()) return;
            NoticeMessage = string.Empty;
            ErrorMessage = UserValidator.Validate(Name, Email)
                ?? UserValidator.ValidatePassword(Password, ConfirmPassword)
                ?? string.Empty;
            if (HasError) return;

            string name = Name.Trim();
            string email = UserValidator.NormalizeEmail(Email);
            string password = Password;
            await RunBusyAsync(async () =>
            {
                await _session.RegisterUserAsync(name, email, password);
                if (_isClosed) return;

                Name = string.Empty;
                Email = email;
                ConfirmPassword = string.Empty;
                SelectedTabIndex = 0;
                NoticeMessage = "Akun berhasil dibuat. Silakan masuk dengan email dan password tersebut.";
                await _session.LoginAsync(email, password);
                Password = string.Empty;
                if (!_isClosed) LoginSucceeded?.Invoke();
            });
        }

        [RelayCommand]
        private void ShowRegister()
        {
            ErrorMessage = string.Empty;
            NoticeMessage = string.Empty;
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            SelectedTabIndex = 1;
        }

        [RelayCommand]
        private void ShowLogin()
        {
            ErrorMessage = string.Empty;
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            SelectedTabIndex = 0;
        }

        private async Task RunBusyAsync(Func<Task> operation)
        {
            IsBusy = true;
            ErrorMessage = string.Empty;
            try
            {
                await operation();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex is ArgumentException or UnauthorizedAccessException
                    ? ex.Message
                    : DatabaseErrorMessage.From(ex, AppData.DatabaseInfo);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
