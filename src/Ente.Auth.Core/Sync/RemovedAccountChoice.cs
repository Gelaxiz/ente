namespace Ente.Auth.Core.Sync;

public enum RemovedAccountChoice
{
    KeepOnDevice,
    SyncBack,
    DeleteFromDevice
}

public sealed record RemovedAccountNotice(Guid LocalId, string RemoteId, string DisplayName, bool RegisteredOnDevice);

public interface IRemovedAccountPrompt
{
    Task<RemovedAccountChoice> ChooseAsync(RemovedAccountNotice notice, TimeSpan limit, CancellationToken cancellationToken = default);
}
