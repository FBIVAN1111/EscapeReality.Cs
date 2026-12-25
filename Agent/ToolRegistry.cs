using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EscapeReality.Agent;

public sealed record ToolResult(bool Success,string Output,string Evidence="");
public interface IAgentTool{
    string? Review(Step step);
    Task<ToolResult> ExecuteAsync(Step step,CancellationToken ct);
}
public sealed class ToolRegistry(Tools tools)
{
    private readonly Dictionary<string,IAgentTool> entries=new(StringComparer.OrdinalIgnoreCase){
        [nameof(PowerShellTool)]=new PowerShellTool(tools),
        [nameof(FileSystemTool)]=new FileSystemTool(tools),
        [nameof(DesktopTool)]=new DesktopTool(),
        [nameof(InternetTool)]=new InternetTool(),
        [nameof(GitTool)]=new GitTool(tools)
    };
    public IAgentTool? Resolve(string name)=>entries.GetValueOrDefault(name);
}

public sealed class PowerShellTool(Tools tools): IAgentTool
{
    private string? path;
    internal static string Command(Step step){
        if(step.operation=="run"){
            if(string.IsNullOrWhiteSpace(step.value)||step.value.Length>8000||step.value.Contains('\0'))
                throw new ArgumentException("Provide a PowerShell script of 1 to 8000 characters.");
            return step.value;
        }
        if(step.operation=="query" && Regex.IsMatch(step.value,@"\A(Get-Location|Get-ChildItem -Name|git --version|dotnet --version|Write-Output [a-zA-Z0-9 _.-]+)\z",RegexOptions.IgnoreCase)
            && !string.IsNullOrWhiteSpace(step.expected))return step.value;
        var name=step.operation=="add_path"?step.argument:step.value;
        if(step.operation is not ("add_path" or "resolve") || !Regex.IsMatch(name,@"\A[a-zA-Z0-9_][a-zA-Z0-9_.-]{0,100}\z"))
            throw new InvalidOperationException("Unsupported shell operation or invalid command name.");
        return "(Get-Command -Name '"+name+"' -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source";
    }
    private string? Target(Step s){
        if(s.operation!="add_path")return path;
        var folder=tools.Resolve(s.value);
        if(folder.Contains(';')||!Directory.Exists(folder))throw new IOException("Invalid PATH folder.");
        return folder;
    }
    public string Review(Step step)=>Command(step)+(step.operation=="run"?"\nRuns once under your Windows account, with a 120 second timeout.":"\nFresh PowerShell verification repeats successful lookups once.")+
        (Target(step) is string p?"\nPATH prefix for this run only: "+p:"");
    public async Task<ToolResult> ExecuteAsync(Step step,CancellationToken ct){
        var cmd=Command(step);
        var target=Target(step);
        var result=await tools.Shell(cmd,step.operation=="run"?120:20,false,ct,target);
        var node=JsonNode.Parse(result)!;
        var good=Tools.ShellSuccess(result);
        if(step.operation=="run"){
            var text=node["stdout"]!.ToString().Trim();
            var error=node["stderr"]!.ToString().Trim();
            return new(good,error.Length==0?text:text+"\nstderr: "+error,"exit="+node["exit_code"]+" timeout="+node["timed_out"]);
        }
        var output=(good?node["stdout"]:node["stderr"])?.ToString().Trim()??"";
        return new(good,output,"exit="+node["exit_code"]+" timeout="+node["timed_out"]);
    }
    public async Task<ToolResult> VerifyAsync(Step step,ToolResult first,CancellationToken ct){
        if(step.operation=="run"){
            ct.ThrowIfCancellationRequested();
            bool matches=first.Output.Contains(step.expected,StringComparison.OrdinalIgnoreCase);
            return first with { Success=first.Success&&matches, Evidence=first.Evidence+
                (step.expected.Length==0?"; process status only":matches?"; expected output found":"; expected output missing") };
        }
        var second=await ExecuteAsync(step,ct);
        bool valid=second.Success && first.Output==second.Output &&
            first.Output.Contains(step.expected,StringComparison.OrdinalIgnoreCase);
        if(step.operation is "resolve" or "add_path"){
            valid &= File.Exists(first.Output);
            if(step.operation=="add_path"){
                var target=Target(step)!;
                valid &= string.Equals(Path.GetDirectoryName(first.Output),target,StringComparison.OrdinalIgnoreCase);
                if(valid)path=target;
            }
        }
        return new(valid,first.Output,first.Evidence+"; fresh shell "+second.Evidence+"; matching output="+valid);
    }
}

public sealed class GitTool(Tools tools): IAgentTool
{
    public string? Review(Step step)=>null;
    public async Task<ToolResult> ExecuteAsync(Step step,CancellationToken ct){
        var args=step.operation switch {
            "status"=>"status --porcelain=v1 -uno",
            "diff"=>"diff --stat --no-ext-diff --no-textconv",
            "log"=>"log -5 --oneline --no-show-signature",
            _=>throw new ArgumentException("Git supports status, diff or log only.")};
        var git=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Git","cmd","git.exe");
        if(!File.Exists(git))throw new FileNotFoundException("Git for Windows not found.");
        var root=tools.Resolve(".git");
        if(!Directory.Exists(root))throw new IOException("Select a Git repository root.");
        var json=await tools.Shell("& '"+git.Replace("'","''")+"' --no-pager --no-optional-locks -c core.fsmonitor=false "+args+"; exit $LASTEXITCODE",20,false,ct);
        var data=JsonNode.Parse(json)!;
        bool success=Tools.ShellSuccess(json);
        return new(success,data[success?"stdout":"stderr"]!.ToString(),"git exit="+data["exit_code"]);
    }
}

public sealed class FileSystemTool(Tools tools): IAgentTool
{
    public string? Review(Step step)=>step.operation=="patch"?"Replace exact text in these workspace files. Back up all originals first.\n"+step.value:null;
    public async Task<ToolResult> ExecuteAsync(Step s,CancellationToken ct){
        if(s.operation=="patch")return await Patch(s.value,ct);
        var name=s.operation switch {"read"=>"read_file","search"=>"search_files","list"=>"list_directory",
            _=>throw new ArgumentException("Unsupported file operation.")};
        var args=new JsonObject();
        if(name=="search_files")args["query"]=s.value;
        else args["path"]=s.value.Length==0?".":s.value;
        var output=await tools.Execute(name,args,false,ct);
        return new(true,output,"workspace "+s.operation+" completed");
    }

    private sealed record Change(string path,string old_text,string new_text);
    private async Task<ToolResult> Patch(string json,CancellationToken ct){
        var changes=JsonSerializer.Deserialize<Change[]>(json)??[];
        if(changes.Length is <1 or >20)throw new ArgumentException("Expected 1–20 files.");
        var folder=Path.Combine(Path.GetDirectoryName(Audit.Dir)!,"work","patches",DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ")+"-"+Guid.NewGuid().ToString("N"));
        var originals=new Dictionary<string,Outcome.FileState>(StringComparer.OrdinalIgnoreCase);
        foreach(var change in changes){
            ct.ThrowIfCancellationRequested();
            var target=tools.Resolve(change.path);
            if(!File.Exists(target)||new FileInfo(target).Length>1048576 || change.old_text.Length==0 || !originals.TryAdd(target,Outcome.FileStatus(target)))
                throw new IOException("Invalid patch target: "+change.path);
            var text=await File.ReadAllTextAsync(target,ct);
            if(!text.Contains(change.old_text)||text.IndexOf(change.old_text,StringComparison.Ordinal)!=text.LastIndexOf(change.old_text,StringComparison.Ordinal))
                throw new IOException("Expected one exact match in "+change.path);
            var backup=Path.Combine(folder,"files",Path.GetRelativePath(tools.Workspace,target));
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            File.Copy(target,backup);
            if(Outcome.FileStatus(backup)!=originals[target])throw new IOException("Snapshot mismatch.");
        }
        File.WriteAllText(Path.Combine(folder,"manifest.json"),JsonSerializer.Serialize(originals));
        var applied=new List<string>();
        try{
            foreach(var c in changes){
                var target=tools.Resolve(c.path);
                if(originals[target]!=Outcome.FileStatus(target))throw new IOException("Target changed since backup.");
                var args=JsonSerializer.SerializeToNode(c)!.AsObject();
                await tools.Execute("edit_file",args,false,ct);
                applied.Add(target);
            }
        }catch(Exception ex) when(ex is not OperationCanceledException){
            throw new IOException($"Patch stopped after {applied.Count} files. Original snapshots: {folder}. {ex.Message}",ex);
        }
        return new(true,$"Verified {applied.Count} file writes.",folder);
    }
}
