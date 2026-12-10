using System.IO;

namespace KaroSmart.Wpf.ViewModels;

public sealed class IntegrationsViewModel : ViewModelBase
{
    private string _smsHost = "";
    private int _smsPort = 8080;
    private string _smsUser = "sms";
    private string _smsPassword = "";
    private string _updateCurrent = "";
    private string _updateLatest = "checking…";
    private string _updateUrl = "";
    private string _snapshotFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "KaroSmart_Backups");
    private string _importPath = "";
    private string _status = "";

    public IntegrationsViewModel()
    {
        SaveSmsCommand = new RelayCommand(_ => SaveSms());
        TestSmsCommand = new RelayCommand(async _ => await TestSms());
        CheckUpdateCommand = new RelayCommand(async _ => await CheckUpdate());
        ExportSnapshotCommand = new RelayCommand(_ => ExportSnapshot());
        ImportSnapshotCommand = new RelayCommand(_ => ImportSnapshot());
        ResetDataCommand = new RelayCommand(_ => ResetData());

        _smsHost = AppServices.Sms.Host;
        _smsPort = AppServices.Sms.Port;
        _smsUser = AppServices.Sms.Username;
        _updateCurrent = AppServices.Updates.Current;
    }

    public ICommand SaveSmsCommand { get; }
    public ICommand TestSmsCommand { get; }
    public ICommand CheckUpdateCommand { get; }
    public ICommand ExportSnapshotCommand { get; }
    public ICommand ImportSnapshotCommand { get; }
    public ICommand ResetDataCommand { get; }

    public string SmsHost { get => _smsHost; set => SetField(ref _smsHost, value); }
    public int SmsPort { get => _smsPort; set => SetField(ref _smsPort, value); }
    public string SmsUser { get => _smsUser; set => SetField(ref _smsUser, value); }
    public string SmsPassword { get => _smsPassword; set => SetField(ref _smsPassword, value); }
    public string UpdateCurrent { get => _updateCurrent; set => SetField(ref _updateCurrent, value); }
    public string UpdateLatest { get => _updateLatest; set => SetField(ref _updateLatest, value); }
    public string UpdateUrl { get => _updateUrl; set => SetField(ref _updateUrl, value); }
    public string SnapshotFolder { get => _snapshotFolder; set => SetField(ref _snapshotFolder, value); }
    public string ImportPath { get => _importPath; set => SetField(ref _importPath, value); }
    public string Status { get => _status; set => SetField(ref _status, value); }

    private void SaveSms()
    {
        try { AppServices.Sms.SaveSettings(SmsHost, SmsPort, SmsUser, SmsPassword); SmsPassword = ""; Status = "SMS gateway settings saved (password encrypted at rest)."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private async Task TestSms()
    {
        Status = "Testing gateway…";
        var result = await AppServices.Sms.TestConnectionAsync();
        Status = result.Ok ? result.Detail : $"Failed: {result.Detail}";
    }

    private async Task CheckUpdate()
    {
        Status = "Checking GitHub releases…";
        var info = await AppServices.Updates.CheckAsync();
        UpdateCurrent = info.Current;
        UpdateLatest = info.Latest ?? "no release";
        UpdateUrl = info.ReleaseUrl;
        Status = info.Error is not null
            ? $"Check unavailable: {info.Error}"
            : info.HasUpdate ? $"Update available: v{info.Latest} (this build {info.Current})." : $"You are on the latest checked version ({info.Current}).";
    }

    private void ExportSnapshot()
    {
        try { var path = AppServices.Sync.ExportSnapshot(SnapshotFolder); Status = $"Snapshot exported: {path}"; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void ImportSnapshot()
    {
        try { AppServices.Sync.ImportSnapshot(ImportPath.Trim()); Status = "Snapshot restored. Restart the application to use the restored database."; }
        catch (Exception ex) { Status = ex.Message; }
    }

    private void ResetData()
    {
        try { Status = AppServices.Reset.ResetTransactionalData(); }
        catch (Exception ex) { Status = ex.Message; }
    }
}
