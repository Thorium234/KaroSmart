using System.IO;
using System.IO;
using HesabuDeskPro.Core.Security;
using HesabuDeskPro.Data;

namespace HesabuDeskPro.Wpf.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private string _chainStatus = "";
    private string _status = "";
    private string _oldPassword = "";
    private string _newPassword = "";
    private string _backupFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "HesabuDeskPro_Backups");

    public SettingsViewModel()
    {
        BackupCommand = new RelayCommand(_ => Backup());
        VerifyChainCommand = new RelayCommand(_ => VerifyChain());
        ChangePasswordCommand = new RelayCommand(_ => ChangePassword());
        VerifyChain();
    }

    public string DbPath => Data.Database.Instance.DatabasePath;
    public string SealingStatus => IntegrityKey.IsKeyed
        ? "Ledger/receipts sealed with keyed HMAC-SHA256 (v3)."
        : "WARNING: unkeyed legacy SHA-256 fallback (v2); configure integrity.key or SCHACCS_MASTER_KEY.";
    public string ChainStatus { get => _chainStatus; set => SetField(ref _chainStatus, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }
    public string OldPassword { get => _oldPassword; set => SetField(ref _oldPassword, value); }
    public string NewPassword { get => _newPassword; set => SetField(ref _newPassword, value); }
    public string BackupFolder { get => _backupFolder; set => SetField(ref _backupFolder, value); }

    public ICommand BackupCommand { get; }
    public ICommand VerifyChainCommand { get; }
    public ICommand ChangePasswordCommand { get; }

    private void Backup()
    {
        try
        {
            var path = AppServices.Backup.Backup(BackupFolder);
            Status = $"Backup created: {path}";
        }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void VerifyChain()
    {
        ChainStatus = AppServices.Engine.VerifyChain()
            ? "Ledger hash chain verified OK."
            : "Ledger hash chain verification FAILED.";
    }

    private void ChangePassword()
    {
        try
        {
            AppServices.Auth.ChangeOwnPassword(OldPassword.ToCharArray(), NewPassword.ToCharArray());
            Status = "Password changed.";
            OldPassword = NewPassword = "";
        }
        catch (Exception ex) { Status = ex.Message; }
    }
}
