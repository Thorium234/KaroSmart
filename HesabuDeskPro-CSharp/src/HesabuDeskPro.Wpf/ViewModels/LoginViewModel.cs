using System.Windows.Input;
using HesabuDeskPro.Services;

namespace HesabuDeskPro.Wpf.ViewModels;

public sealed class LoginViewModel : ViewModelBase
{
    private string _username = "";
    private string _displayName = "";
    private string _statusMessage = "";
    private bool _isSetupMode;

    public LoginViewModel()
    {
        SubmitCommand = new RelayCommand(_ => Submit(PasswordProvider?.Invoke() ?? ""));
    }

    public Func<string>? PasswordProvider { get; set; }
    public Action? OnSuccess { get; set; }

    public ICommand SubmitCommand { get; }

    public bool IsSetupMode
    {
        get => _isSetupMode;
        set { if (SetField(ref _isSetupMode, value)) OnPropertyChanged(nameof(IsNotSetupMode)); }
    }

    public bool IsNotSetupMode => !_isSetupMode;

    public string Username { get => _username; set => SetField(ref _username, value); }
    public string DisplayName { get => _displayName; set => SetField(ref _displayName, value); }
    public string StatusMessage { get => _statusMessage; set => SetField(ref _statusMessage, value); }

    public void Submit(string password)
    {
        try
        {
            if (IsSetupMode)
            {
                if (string.IsNullOrWhiteSpace(DisplayName)) { StatusMessage = "Display name is required."; return; }
                var created = AppServices.Auth.CreateInitialAdmin(Username.Trim(), DisplayName.Trim(), password.ToCharArray());
                if (!created) { StatusMessage = "Administrator account already exists."; IsSetupMode = false; return; }
                CurrentSession.SignIn(Username.Trim(), DisplayName.Trim(), Core.Enums.UserRole.Admin);
                OnSuccess?.Invoke();
                return;
            }

            var result = AppServices.Auth.Authenticate(Username.Trim(), password.ToCharArray());
            if (result.Success && result.User is not null)
            {
                CurrentSession.SignIn(result.User.Username, result.User.DisplayName, result.User.Role);
                OnSuccess?.Invoke();
            }
            else
            {
                StatusMessage = result.Message;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }
}
