using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EscapeReality.Agent;

public sealed partial class Tools
{
    public static bool IsSelfCheck(string goal)=>Regex.IsMatch(goal.Trim(),
        @"^(?:please\s+)?(?:fix|repair|check|diagnose|test)\s+(?:my\s+)?(?:powershell|pwsh)(?:\s+(?:to make it fix itself|self[- ]?repair|self[- ]?check))?[.!?]*$",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    private const string Probe="Get-ChildItem -Names";
    private static readonly Dictionary<string,string> Repairs=new(StringComparer.OrdinalIgnoreCase){
        [Probe]="Get-ChildItem -Name",
        ["Get-ChildItem -Namess"]="Get-ChildItem -Name",
        ["Get-ChildItem -NameOnly"]="Get-ChildItem -Name",
        ["Get-ChildItem -NamesOnly"]="Get-ChildItem -Name"
    };
    public static string Review(string tool,string raw,JsonObject args){
        if(tool=="powershell_self_check")return "Read-only PowerShell check\n$PSVersionTable.PSVersion.ToString()\nGet-Location\nWrite-Output ER_CHECK\nGet-ChildItem -Names (intentional test error)\nRetry once with Get-ChildItem -Name";
        if(tool=="run_powershell" && Repairs.TryGetValue(args["command"]?.ToString().Trim()??"",out var retry))
            return tool+" "+raw+"\nOn a parameter error, retry once with "+retry;
        return tool+" "+raw;
    }
    public static bool ShellSuccess(string result){
        var r=JsonNode.Parse(result)!;
        return r["exit_code"]!.GetValue<int>()==0 && !r["timed_out"]!.GetValue<bool>() &&
            string.IsNullOrWhiteSpace(r["stderr"]?.GetValue<string>());
    }
    private async Task<string> RunChecked(string command,int timeout,bool auto,CancellationToken ct){
        var original=command.Trim();
        if(!Repairs.TryGetValue(original,out var replacement))return await Shell(command,timeout,auto,ct);
        // Only exact, fixed read-only forms may enter this path. Never replay arbitrary scripts.
        var fixedProbe=Repairs.Keys.Single(k=>StringComparer.OrdinalIgnoreCase.Equals(k,original));
        using var budget=CancellationTokenSource.CreateLinkedTokenSource(ct);
        if(timeout is <1 or >120)throw new ArgumentException("Invalid timeout.");
        budget.CancelAfter(TimeSpan.FromSeconds(timeout));
        try {
            var first=JsonNode.Parse(await Shell(fixedProbe,timeout,false,budget.Token))!;
            if(first["timed_out"]!.GetValue<bool>() || first["exit_code"]!.GetValue<int>()==0 ||
               !first["stderr"]!.ToString().Contains(fixedProbe.Split('-').Last(),StringComparison.OrdinalIgnoreCase))
                return first.ToJsonString();
            budget.Token.ThrowIfCancellationRequested();
            var last=JsonNode.Parse(await Shell(replacement,timeout,true,budget.Token))!;
            last["retry_command"]=replacement;
            last["first_exit_code"]=first["exit_code"]!.DeepClone();
            last["first_error"]=first["stderr"]!.DeepClone();
            return last.ToJsonString();
        } catch(OperationCanceledException) when(!ct.IsCancellationRequested){
            throw new TimeoutException("PowerShell retry timed out.");
        }
    }

    private async Task<string> SelfCheck(CancellationToken ct){
        async Task<string> Check(string command){
            var response=await RunChecked(command,12,true,ct);
            if(!ShellSuccess(response))throw new IOException(command+" failed: "+response);
            return JsonNode.Parse(response)!["stdout"]!.GetValue<string>().Trim();
        }
        var version=await Check("$PSVersionTable.PSVersion.ToString()");
        if(!Version.TryParse(version,out _))throw new IOException("Invalid PowerShell version response.");
        await Check("Get-Location");
        if(await Check("Write-Output ER_CHECK")!="ER_CHECK")throw new IOException("PowerShell output check failed.");
        var test=await RunChecked(Probe,12,true,ct);
        var report=JsonNode.Parse(test)!;
        if(!ShellSuccess(test)||report["retry_command"]==null||report["first_exit_code"]!.GetValue<int>()==0)
            throw new IOException("Could not verify command recovery. "+test);
        return $"PowerShell {version} started and passed the workspace and output checks.\n\nRecovery test passed. The intentional Get-ChildItem -Names error (exit {report["first_exit_code"]}) was corrected to Get-ChildItem -Name and the retry exited 0.\n\nNo installation or profile changes were made. For a different failure, send the exact command and error.";
    }
}
