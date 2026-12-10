using System.Collections.ObjectModel;
using HesabuDeskPro.Core.Enums;
using HesabuDeskPro.Core.Models;

namespace HesabuDeskPro.Wpf.ViewModels;

public sealed class UsersViewModel : ViewModelBase
{
    private string _username = "";
    private string _displayName = "";
    private string _selectedRole = "Bursar";
    private string _password = "";
    private string _status = "";
    private UserAccount? _selected;

    public UsersViewModel()
    {
        Roles = Enum.GetNames<UserRole>().ToList();
        RefreshCommand = new RelayCommand(_ => Refresh());
        CreateCommand = new RelayCommand(_ => Create());
        ResetCommand = new RelayCommand(_ => ResetPassword(), _ => _selected is not null);
        DisableCommand = new RelayCommand(_ => ToggleDisable(), _ => _selected is not null);
        DeleteCommand = new RelayCommand(_ => Delete(), _ => _selected is not null);
        Refresh();
    }

    public ObservableCollection<UserAccount> Users { get; } = new();
    public List<string> Roles { get; }
    public ICommand RefreshCommand { get; }
    public ICommand CreateCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand DisableCommand { get; }
    public ICommand DeleteCommand { get; }

    public string Username { get => _username; set => SetField(ref _username, value); }
    public string DisplayName { get => _displayName; set => SetField(ref _displayName, value); }
    public string SelectedRole { get => _selectedRole; set => SetField(ref _selectedRole, value); }
    public string Password { get => _password; set => SetField(ref _password, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    public UserAccount? SelectedUser
    {
        get => _selected;
        set
        {
            SetField(ref _selected, value);
            ResetCommand.RaiseCanExecuteChanged();
            DisableCommand.RaiseCanExecuteChanged();
            DeleteCommand.RaiseCanExecuteChanged();
        }
    }

    public void Refresh()
    {
        Users.Clear();
        foreach (var u in AppServices.Auth.ListUsers()) Users.Add(u);
    }

    private void Create()
    {
        try
        {
            var role = UserRoles.Parse(SelectedRole);
            AppServices.Auth.CreateUser(Username.Trim(), DisplayName.Trim(), role, Password.ToCharArray());
            Status = $"User {Username} created.";
            Username = DisplayName = Password = "";
            Refresh();
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void ResetPassword()
    {
        if (_selected is null) return;
        try
        {
            AppServices.Auth.ResetPassword(_selected.Username, Password.ToCharArray());
            Status = $"Password reset for {_selected.Username}.";
            Password = "";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void ToggleDisable()
    {
        if (_selected is null) return;
        try
        {
            AppServices.Auth.SetDisabled(_selected.Username, !_selected.Disabled);
            Refresh();
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void Delete()
    {
        if (_selected is null) return;
        try
        {
            AppServices.Auth.DeleteUser(_selected.Username);
            Refresh();
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
