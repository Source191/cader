using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>Stub.</summary>
public sealed class TabProfileDecision(IUserConfig store, ILastRunVersion lastRun, CurrentSettings settings, DiagnosticLog log)
{
    public Task<bool> DecideAsync() => Task.FromResult(store is null && lastRun is null && settings is null && log is null);
}
