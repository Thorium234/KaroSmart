namespace HesabuDeskPro.Services.Features;

/// <summary>
/// Deferred modules kept as documented seams. Logic/screens from the Java project
/// not yet ported; see docs/PORTING_NOTES.md for the migration queue.
/// None of these methods persist secrets or perform network writes until enabled.
/// </summary>
public static class DeferredFeatures
{
    public const string Notice = "Deferred module: see docs/PORTING_NOTES.md";
}

public sealed class SmsGatewayStub
{
    public bool IsConfigured => false;

    public Task SendAsync(string phoneNumber, string message) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (SMS gateway)");
}

public sealed class SyncEngineStub
{
    public string Status => "Disabled: no remote datasource configured.";

    public Task SyncAsync() =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (remote DB sync)");
}

public sealed class UpdateServiceStub
{
    public bool AutoUpdateEnabled => false;

    // Review fix carried into the design: the updater must download the published
    // checksums.txt asset and match the installer filename to its SHA-256 before
    // download; the GitHub release asset JSON itself never carries a digest field.
    public Task<Version?> CheckForUpdateAsync() => Task.FromResult<Version?>(null);
}

public sealed class ProcurementStub
{
    public Task<object> CreateSupplierAsync(object supplier) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (procurement)");

    public Task<object> CreateTenderAsync(object tender) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (tenders)");

    public Task<object> CreateContractAsync(object contract) =>
        throw new NotSupportedException(DeferredFeatures.Notice + " (contracts)");
}
