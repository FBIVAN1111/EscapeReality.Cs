using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using EscapeReality.Agent;
using Microsoft.Web.WebView2.Core;

namespace EscapeReality.Cs;

public partial class MainWindow : Window
{
    private bool _hotkey;
    private const int HotkeyId = 0x4552;
    private const uint ModControlAlt = 0x0002 | 0x0001;
    private const uint VkEscape = 0x1B;

    private readonly OllamaClient _ollama = new();
    private readonly AutonomousLoop _loop = new();
    private CancellationTokenSource? _cts;
    private HwndSource? _hwndSource;
    private AutonomyConfig _autonomy = new();
    private System.Windows.Threading.DispatcherTimer? _liveTimer;

    private string[] _models = [];
    private Capture.Display[] _screens = [];
    private bool _initialized, _policyRendered;
    private List<string>? _startupFailures;
    private TaskCompletionSource<bool>? _approval;
    private string? _ticket;

    private async Task<bool> ApproveAsync(string ticket,string description,CancellationToken ct)
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _approval=tcs;
        _ticket=ticket;
        Emit("approval",new {ticket,description});
        try { return await tcs.Task.WaitAsync(ct); }
        finally { _approval=null; _ticket=null; }
    }

    private async Task<bool> GrantAsync(AutonomyPolicy policy,RunBudget budget,string workspace,string screen,bool agent,CancellationToken ct)
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ticket = Guid.NewGuid().ToString("N");
        _approval=tcs;
        _ticket=ticket;
        Emit("approval",new {
            ticket, kind="grant",
            workspace,screen,engine=agent?"Codex":"Ollama",
            shell=policy.PermissiveShell?"Permissive":"Allowlisted commands",
            destructive=policy.AllowDestructive, replans=budget.MaxReplans, failures=budget.MaxConsecutiveFailures,
            ceiling=policy.MaxTier.ToString(), actions=budget.MaxActions, minutes=budget.MaxWallClock.TotalMinutes
        });
        try { return await tcs.Task.WaitAsync(ct); }
        finally { _approval=null; _ticket=null; }
    }

    private static int MaxSteps =>
        int.TryParse(Environment.GetEnvironmentVariable("ER_MAX_STEPS"), out var n) ? Math.Clamp(n,1,200) : 200;

    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(handle);
        _hwndSource?.AddHook(WndProc);
        _hotkey=RegisterHotKey(handle, HotkeyId, ModControlAlt, VkEscape);
        _autonomy=AutonomyConfig.Load();

        await WebView.EnsureCoreWebView2Async();
        string wwwroot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        Directory.CreateDirectory(wwwroot);
        WebView.CoreWebView2.SetVirtualHostNameToFolderMapping("app.local", wwwroot, CoreWebView2HostResourceAccessKind.Allow);
        WebView.CoreWebView2.NavigationStarting += (_,e) => { if(e.Uri!="https://app.local/index.html") e.Cancel=true; };
        WebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
        WebView.Source = new Uri("https://app.local/index.html");

        _liveTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _liveTimer.Tick += (_, _) => { try { var d = Capture.Displays().FirstOrDefault(); if (d == null) return; var (png, _, _, _, _) = Capture.ScreenPng(d, 640); Emit("live", Convert.ToBase64String(png)); } catch { } };
        _liveTimer.Start();
        // The renderer requests configuration after installing its bridge listener.
    }

    private static string? LaunchGoal(){
        var env=Environment.GetEnvironmentVariable("ER_GOAL");
        if(!string.IsNullOrWhiteSpace(env))return env;
        var path=Path.Combine(AppContext.BaseDirectory,"goal.txt");
        return File.Exists(path)?File.ReadAllText(path).Trim():null;
    }

    private async Task<object> ConfigurationAsync()
    {
        _startupFailures ??= _autonomy.Validate();
        string[] models;
        try { models=await _ollama.ModelsAsync(); }
        catch(Exception ex) when(ex is System.Net.Http.HttpRequestException or OperationCanceledException){models=[];}
        _models = models;
        _screens = Capture.Displays();
        var first = !_initialized;
        _initialized = true;
        return new {
            policyFailures=_startupFailures, models, maxSteps = MaxSteps, goal = first ? LaunchGoal() : null,
            emergency=_hotkey, workspace=Threads.DefaultWorkspace,settings=Threads.Settings(),
            autonomy = new { enabled=_autonomy.Enabled, profile=_autonomy.Profile,
                allowDestructive=_autonomy.AllowDestructive, maxMinutes=_autonomy.MaxMinutes,
                maxReplans=_autonomy.MaxReplans },
            screens = _screens.Select(d => new { name = d.Name, primary = d.Primary,
                x = d.Bounds.X, y = d.Bounds.Y, width = d.Bounds.Width, height = d.Bounds.Height })
        };
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0312 && wParam.ToInt32() == HotkeyId) { CancelRun(); handled = true; }
        return IntPtr.Zero;
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if(e.Source!="https://app.local/index.html")return;
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var root = doc.RootElement;
        string id = root.TryGetProperty("id", out var idEl) ? (idEl.GetString() ?? "") : "";
        string cmd = root.TryGetProperty("cmd", out var cmdEl) ? (cmdEl.GetString() ?? "") : "";

        object? payload = null;
        string? error = null;
        try
        {
            switch (cmd)
            {
                case "config":
                    if (_cts != null) throw new InvalidOperationException("Stop the run before refreshing.");
                    payload = await ConfigurationAsync();
                    break;
                case "policyReady":
                    _policyRendered=_initialized && _startupFailures is {Count:0};
                    payload=_policyRendered;
                    break;
                case "autonomy":
                    if (_cts != null) throw new InvalidOperationException("Stop the run before changing autonomy.");
                    _autonomy = JsonSerializer.Deserialize<AutonomyConfig>(
                        root.GetProperty("config").GetRawText(),
                        new JsonSerializerOptions{PropertyNameCaseInsensitive=true}) ?? new AutonomyConfig();
                    _autonomy.Save();
                    payload = _autonomy;
                    break;
                case "policy":
                    payload = _autonomy.ToPolicy().Explain(root.GetProperty("command").GetString() ?? "");
                    break;
                case "runs":
                    payload=await Task.Run(RunJournal.List);
                    break;
                case "transcript":
                    payload=await Task.Run(()=>RunJournal.Load(root.GetProperty("run").GetString()!));
                    break;
                case "image":
                    payload=await Task.Run(()=>RunJournal.Image(root.GetProperty("key").GetString()!, root.GetProperty("thumb").GetBoolean()));
                    break;
                case "threads":
                    payload = Threads.List();
                    break;
                case "history":
                    payload = Threads.Read(root.GetProperty("thread").GetString()!);
                    break;
                case "decision":
                    if(_approval!=null && root.GetProperty("ticket").GetString()==_ticket)
                        _approval.TrySetResult(root.GetProperty("allow").GetBoolean());
                    break;
                case "stats":
                    payload = await Telemetry.ReadAsync();
                    break;
                case "start":
                    string goal = root.TryGetProperty("goal", out var gEl) ? (gEl.GetString() ?? "") : "";
                    payload = await StartRunAsync(goal, root);
                    break;
                case "stop":
                    CancelRun();
                    break;
            }
        }
        catch (OperationCanceledException) { payload = "aborted"; }
        catch (Exception ex) { error = ex.Message; }

        string reply = JsonSerializer.Serialize(new { type = "reply", id, ok = error is null, payload, error });
        if (IsLoaded) WebView.CoreWebView2?.PostWebMessageAsJson(reply);
    }

    private async Task<string> StartRunAsync(string goal, JsonElement options)
    {
        if(!_policyRendered)throw new InvalidOperationException("Startup policy check incomplete.");
        if (_cts != null) throw new InvalidOperationException("Already running.");
        bool agent=options.TryGetProperty("agent",out var a)&&a.ValueKind==JsonValueKind.True;
        bool probe=!agent&&InternetCheck.Matches(goal);
        var model = options.GetProperty("model").GetString() ?? "";
        var screen = options.GetProperty("screen").GetString();
        var display = _screens.SingleOrDefault(d => d.Name == screen)
            ?? throw new InvalidOperationException("Refresh displays.");
        var context = options.GetProperty("context").GetInt32();
        var steps = options.GetProperty("steps").GetInt32();
        var temperature = options.GetProperty("temperature").GetDouble();
        if ((!agent&&!probe&&!_models.Contains(model)) || context is < 1024 or > 131072 || steps < 1 || steps > MaxSteps ||
            !double.IsFinite(temperature) || temperature is < 0 or > 2 || string.IsNullOrWhiteSpace(goal))
            throw new ArgumentException("Check the model, goal and run settings.");
        display.Verify();
        var workspace=options.GetProperty("workspace").GetString()!;
        var tools=new Tools(workspace);
        var thread=Guid.Parse(options.GetProperty("thread").GetString()!).ToString("N");
        string? Reference(string key)=>options.TryGetProperty(key,out var v) && Guid.TryParse(v.GetString(),out var refId)?refId.ToString("N"):null;
        var parent=Reference("parent");
        var earlier=Reference("earlier");
        var history=Threads.Read(parent??thread);

        var mode=options.GetProperty("mode").GetString()??"ask";
        var (config, autonomyNote)=_autonomy.ForRunWithNote(mode);
        var auto=mode is "auto" or "all";
        var autonomous=(_autonomy.Enabled||auto)&&!probe;
        var limit=agent&&!autonomous?Math.Min(6,steps):steps;
        var journal=new RunJournal(thread,parent,earlier,goal,limit,agent?"codex":"ollama");
        void Publish(string channel,object? value){journal.Record(channel,value);Emit(channel,value);}

        if(autonomous && !_hotkey)throw new InvalidOperationException("Full Auto requires the Ctrl+Alt+Esc emergency shortcut. Close conflicting instances.");
        if(!agent&&!probe)Threads.Settings(new {workspace,model,screen,temperature,context,steps});
        RunBudget? runBudget=(autonomous||probe)?new RunBudget{
            MaxActions=steps,MaxWallClock=TimeSpan.FromMinutes(Math.Clamp(_autonomy.MaxMinutes,1,240)),
            MaxConsecutiveFailures=3,MaxReplans=Math.Clamp(_autonomy.MaxReplans,0,50)
        }:null;
        _cts = new CancellationTokenSource();
        using var deadline=runBudget?.Start(_cts.Token);
        var token=deadline?.Token??_cts.Token;
        Emit("state", "running");
        var outcome="error";
        try
        {
            AutonomyPolicy? policy=null;
            if(autonomous){
                var failures=config.Validate();
                if(failures.Count!=0){
                    Publish("error","Policy checks failed. "+string.Join(", ",failures));
                    return outcome="blocked";
                }
                policy=config.ToPolicy();
            }
            if(agent){
                string notice=$"Use Codex for this run only?\nThe current goal, tool descriptions, and local results (including file contents, names and command output) may be sent to OpenAI for planning and revisions. Account limits or charges may apply. No prior chat or browser tools. Window metadata and screenshot paths may be sent. Images stay local. Up to {limit} actions. This consent only covers cloud planning.";
                if(!await ApproveAsync(Guid.NewGuid().ToString("N"),notice,token)){
                    Publish("note","Cloud access declined. No Codex request sent.");
                    outcome="stopped";return outcome;
                }
                token.ThrowIfCancellationRequested();
            }
            if(policy!=null && runBudget!=null){
                if(mode=="all"){
                    Publish("note",(autonomyNote is not null?autonomyNote+" ":"")+"Blanket run grant active · unrestricted tools · "+limit+" actions maximum.");
                }else if(!await GrantAsync(policy,runBudget,workspace,display.Name,agent,token)){
                    Publish("note","Grant declined. Shell, writes and desktop actions require review.");
                    policy=null;
                }else Publish("note","Run grant accepted · "+limit+" actions maximum.");
            }
            if(agent){
                Publish("note","Codex · planning with local verification");
                var execution=await Task.Run(async ()=>{
                    using var provider=new CodexProvider(tools.Workspace);
                    var memory=new MemoryStore(Path.Combine(Path.GetDirectoryName(Audit.Dir)!,"agent.db"),thread);
                    var runner=new Orchestrator(provider,new ToolRegistry(tools),memory,ApproveAsync,Publish,steps,policy,runBudget);
                    return await runner.RunAsync(goal,token);
                },token);
                token.ThrowIfCancellationRequested();
                history.Add(new {role="user",content=goal});
                history.Add(new {role="assistant",content=execution.Answer});
                Threads.Write(thread,history);
                outcome=execution.Outcome??(execution.Success?"done":"blocked");
                return outcome;
            }
            string result = await Task.Run(()=>_loop.ChatLoopAsync(goal,history,tools,auto,steps,display,
                (messages,ct)=>_ollama.ChatAsync(messages,model,context,temperature,s=>Publish("token",s),ct,policy?.AllTools==true),
                ApproveAsync,Publish,()=>Threads.Write(thread,history),token,policy,runBudget),token);
            token.ThrowIfCancellationRequested();
            outcome=result;
            return result;
        }
        catch(OperationCanceledException){
            if(deadline!=null)return outcome=deadline.Checkpoint(Publish);
            outcome=_cts.IsCancellationRequested?"stopped":"error";
            Publish(outcome=="stopped"?"note":"error",outcome=="stopped"?"Stopped by user.":"Provider request timed out.");
            return outcome;
        }
        catch(Exception ex){ Publish("error",ex.Message);return outcome; }
        finally {
            _cts.Dispose(); _cts=null;
            Emit("state","idle");
            journal.Finish(outcome);
        }
    }

    private void CancelRun() => _cts?.Cancel();

    private void Emit(string channel, object? value)
    {
        string json = JsonSerializer.Serialize(new { type = "emit", channel, value });
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Normal, new Action(() => { if (IsLoaded) WebView.CoreWebView2?.PostWebMessageAsJson(json); }));
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        CancelRun();
        var handle = new WindowInteropHelper(this).Handle;
        UnregisterHotKey(handle, HotkeyId);
        _hwndSource?.RemoveHook(WndProc);
        _ollama.Dispose();
    }
}


