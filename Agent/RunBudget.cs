namespace EscapeReality.Agent;

public sealed class RunBudget
{
    public required int MaxActions { get; init; }
    public required TimeSpan MaxWallClock { get; init; }
    public int MaxConsecutiveFailures { get; init; } = 3;
    public int MaxReplans { get; init; } = 10;

    int _actions, _consecutive;
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    public TimeSpan RemainingTime => MaxWallClock - clock.Elapsed;
    public RunDeadline? Deadline { get; private set; }
    public RunDeadline Start(CancellationToken stop) => Deadline = new RunDeadline(stop, RemainingTime);

    public int Replans { get; private set; }
    public int Actions => _actions;

    public string? Charge()
    {
        if (_actions >= MaxActions) return $"Action budget spent ({_actions}/{MaxActions}). Review the transcript.";
        var elapsed = clock.Elapsed;
        if (elapsed >= MaxWallClock) return $"Wall clock spent ({elapsed.TotalMinutes:F0}/{MaxWallClock.TotalMinutes:F0} min). Review the transcript.";
        _actions++;
        return null;
    }

    public string? Fail(bool ok)
    {
        _consecutive = ok ? 0 : _consecutive + 1;
        return _consecutive >= MaxConsecutiveFailures
            ? $"{_consecutive} consecutive failures. Stopping." : null;
    }

    public string? Replan()
    {
        if (++Replans > MaxReplans) return $"Replan budget spent ({Replans - 1}/{MaxReplans}). Stopping.";
        return null;
    }
}

public sealed class RunDeadline : IDisposable
{
    readonly CancellationToken stop;
    readonly CancellationTokenSource linked;
    internal RunDeadline(CancellationToken stop,TimeSpan remaining){
        this.stop=stop;
        linked=CancellationTokenSource.CreateLinkedTokenSource(stop);
        if(remaining<=TimeSpan.Zero)linked.Cancel();
        else linked.CancelAfter(remaining);
    }
    public CancellationToken Token=>linked.Token;
    public string Outcome=>stop.IsCancellationRequested?"stopped":linked.IsCancellationRequested?"budget":"error";
    public string Message=>Outcome switch {
        "stopped"=>"Stopped by user.",
        "budget"=>"Budget exhausted. Wall-clock limit reached.",
        _=>"Provider request timed out."
    };
    public string Checkpoint(Action<string,object?> publish){
        var status=Outcome;
        publish(status=="stopped"?"note":"error",Message);
        return status;
    }
    public void Dispose()=>linked.Dispose();
}
