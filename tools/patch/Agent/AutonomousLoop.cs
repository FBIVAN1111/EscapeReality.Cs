using System.Text.Json;
using static EscapeReality.Agent.DesktopGuard;
using System.Text.Json.Nodes;

namespace EscapeReality.Agent;

public sealed partial class AutonomousLoop
{
    private const int MaxParseRetries = 2;

    public async Task<string> RunAsync(
        string goal,
        Func<string, byte[]?, CancellationToken, Task<JsonElement?>> generate,
        int steps,
        int width,
        Action<string, object?> emit,
        CancellationToken token, Capture.Display display)
    {
        var guard=new Outcome.Guard();
        string feedback="";
        for (int i = 0; i < steps; i++)
        {
            token.ThrowIfCancellationRequested();
            if (i > 0 && Input.CursorInCorner()) { emit("note", "failsafe: cursor cornered"); return "aborted"; }

            var target=DesktopGuard.Identify(GetForegroundWindow());
            var at=Environment.TickCount64;
            var (png, sw, sh, tw, th) = Capture.ScreenPng(display, width);
            var before=Outcome.Snapshot(png);
            emit("shot", Convert.ToBase64String(png));

            JsonObject? action = null;
            for (int attempt = 0; attempt <= MaxParseRetries; attempt++)
            {
                JsonElement? el = await generate(Prompt(goal, i, attempt, tw, th, sw, sh)+feedback, png, token).ConfigureAwait(false);
                if (el is not null)
                {
                    try { action = JsonNode.Parse(el.Value.GetRawText()) as JsonObject; }
                    catch { action = null; }
                }
                if (action is not null) break;
                emit("note", $"unparseable, retry {attempt + 1}");
            }
            if (action is null) { emit("error", "unparseable after retries"); return "error"; }

            string rawJson = action.ToJsonString();
            void Log(object evidence)=>Audit.Write(new { step = i, display = display.Name, left = display.Bounds.Left, top = display.Bounds.Top, goal, action = rawJson, evidence }, png);
            emit("action", rawJson);

            string type = action["type"]?.GetValue<string>() ?? "";
            if (type == "done"){Log("done");return "done";}
            token.ThrowIfCancellationRequested();
            if (!InBounds(action,type,tw,th))
            {
                Log("invalid target");
                emit("error", $"Target outside {tw} × {th} capture. No input sent.");
                return "invalid target";
            }

            if(guard.Repeated(action,before)){
                Log("repeat blocked");
                emit("error","Repeated action blocked after no change.");
                return "blocked";
            }
            display.Verify();
            DesktopGuard.Frame(target,DesktopGuard.Identify(GetForegroundWindow()),display.Bounds,display.Bounds,png,Capture.ScreenPng(display,width).Png,at);
            await ExecuteAsync(target,action, type, sw, sh, tw, th, token, display.Bounds.Left, display.Bounds.Top).ConfigureAwait(false);
            await Task.Delay(250,token).ConfigureAwait(false);
            var after=Outcome.Snapshot(Capture.ScreenPng(display,width).Png);
            var delta=guard.Record(action,before,after);
            Log(delta);
            feedback=Outcome.Feedback(new {action,delta})+" If unchanged, use a different action or stop.";
            emit("outcome",delta);
            emit("done", type);
        }
        return "limit";
    }

    private static bool InBounds(JsonObject action,string type,int tw,int th)
    {
        return DesktopGuard.Bounds(action,type,tw,th);
    }

    private static async Task ExecuteAsync(DesktopGuard.Target target, JsonObject a, string type, int sw, int sh, int tw, int th, CancellationToken token, int left, int top)
    {
        DesktopGuard.Local(target,a,type,sw,sh,tw,th,left,top,token);
        int X(string k) => left + DesktopGuard.Scale(a[k]!.GetValue<int>(),sw,tw);
        int Y(string k) => top + DesktopGuard.Scale(a[k]!.GetValue<int>(),sh,th);
        int I(string k) => a[k]?.GetValue<int>() ?? 0;
        string S(string k) => a[k]?.GetValue<string>() ?? "";

        switch (type)
        {
            case "move": Input.Move(X("x"), Y("y")); break;
            case "click": Input.Click(X("x"), Y("y")); break;
            case "right_click": Input.RightClick(X("x"), Y("y")); break;
            case "double_click": Input.DoubleClick(X("x"), Y("y")); break;
            case "scroll": Input.Scroll(I("amount")); break;
            case "drag": Input.Drag(X("x"), Y("y"), X("x2"), Y("y2")); break;
            case "type": Input.TypeUnicode(S("text")); break;
            case "wait": await Task.Delay(Math.Clamp(I("ms"), 100, 5000), token).ConfigureAwait(false); break;
            case "key": Input.Hotkey(S("key").Split('+')); break;
            case "hotkey":
                if (a["keys"] is JsonArray arr)
                    Input.Hotkey(arr.Select(n => n?.GetValue<string>() ?? "").ToArray());
                break;
        }
    }

    private static string Prompt(string goal, int step, int attempt, int tw, int th, int sw, int sh) =>
        "Return ONLY JSON for one GUI action: " +
        "{\"type\":\"move\",\"x\":0,\"y\":0} | {\"type\":\"click\",\"x\":0,\"y\":0} | " +
        "{\"type\":\"right_click\",\"x\":0,\"y\":0} | {\"type\":\"double_click\",\"x\":0,\"y\":0} | " +
        "{\"type\":\"scroll\",\"amount\":-3} | {\"type\":\"drag\",\"x\":0,\"y\":0,\"x2\":0,\"y2\":0} | " +
        "{\"type\":\"type\",\"text\":\"...\"} | {\"type\":\"wait\",\"ms\":800} | " +
        "{\"type\":\"hotkey\",\"keys\":[\"ctrl\",\"s\"]} | {\"type\":\"done\"}. " +
        $"Use screenshot pixels ONLY. Top left is (0,0), bottom right is ({tw-1},{th-1}). Do not normalize or scale. Goal: {goal} Step: {step}" +
        (attempt > 0 ? " Previous reply was unparseable, JSON only." : "") + " /no_think";
}
