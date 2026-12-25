using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EscapeReality.Agent;

public sealed partial class Tools
{
    private readonly string root;
    internal string Workspace=>root;
    public Tools(string folder)
    {
        if (!Regex.IsMatch(folder, @"^[a-zA-Z]:[\\/]") || !Directory.Exists(folder))
            throw new IOException("Select an existing local workspace folder.");
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (root.Length <= 3) throw new IOException("Select a project folder instead of a drive root.");
        for (DirectoryInfo? d = new(root); d != null; d = d.Parent)
            if (d.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Linked workspace path blocked.");
    }

    public static bool IsShellTask(string goal) =>
        Regex.IsMatch(goal,@"\b(powershell|pwsh)\b",RegexOptions.IgnoreCase) &&
        !Regex.IsMatch(goal,@"\b(window|desktop|screen|click|mouse|keyboard|screenshot|open|browser)\b",RegexOptions.IgnoreCase);

    static bool IsReservedWindowsDeviceName(string part) =>
        Regex.IsMatch(part, @"^(con|prn|aux|nul|conin\$|conout\$|com([1-9]|\u00B9|\u00B2|\u00B3)|lpt([1-9]|\u00B9|\u00B2|\u00B3))(\.|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static object[] Schemas(bool shellOnly=false)
    {
        object Tool(string name,string description,string required,params string[] fields)
        {
            var props = new Dictionary<string,object>();
            foreach (var field in fields)
                props[field] = field switch {
                    "keys" => new { type="array",items=new {type="string"} },
                    "x" or "y" or "x2" or "y2" or "amount" or "timeout_sec" or "ms" => new { type="integer" },
                    "type" => new { type="string", @enum=new[]{"observe","move","click","right_click","double_click","drag","scroll","type","hotkey","wait"} },
                    _ => new { type="string" }
                };
            return new { type="function",function=new {name,description,parameters=new {
                type="object",properties=props,required=required.Split(' ',StringSplitOptions.RemoveEmptyEntries),additionalProperties=false}}};
        }
        object[] all = [
            Tool("list_directory","List workspace entries. Use . for the root.","","path"),
            Tool("read_file","Read a relative UTF-8 text file.","path","path"),
            Tool("write_file","Create or replace a relative UTF-8 text file.","path content","path","content"),
            Tool("edit_file","Replace exactly one occurrence in a UTF-8 file.","path old_text new_text","path","old_text","new_text"),
            Tool("search_files","Find file names containing query below a relative path.","query","query","path"),
            Tool("powershell_self_check","Check runtime, workspace and read-only command recovery. No arguments.",""),
            Tool("run_powershell","Run PowerShell in the workspace, timeout 1-120 seconds. Prefer direct file tools.","command","command","timeout_sec"),
            Tool("desktop_action","First observe, then use screenshot pixels for one action per turn. Drag ends at x2,y2. Use keys for hotkey.","type","type","x","y","x2","y2","keys","text","amount","ms"),
            Tool("internet_check","Test DNS and HTTPS on Cloudflare, Microsoft and Google. No arguments.",""),
            Tool("done","Finish with a short answer.","answer","answer")
        ];
        return shellOnly ? all.Where(t=>JsonSerializer.SerializeToElement(t).GetProperty("function").GetProperty("name").GetString()!="desktop_action").ToArray() : all;
    }

    internal string Resolve(string path)
    {
        if (Path.IsPathRooted(path) || path.Contains(':') || string.IsNullOrWhiteSpace(path))
            throw new IOException("Use a relative workspace path.");
        var full=root;
        foreach (string part in path.Split(['/', '\\'],StringSplitOptions.RemoveEmptyEntries))
        {
            if (part==".") continue;
            if (part.EndsWith('.') || part.EndsWith(' ') || part.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                IsReservedWindowsDeviceName(part))
                throw new IOException("Invalid path component.");
            full=Path.Combine(full,part);
            try {
                if(File.GetAttributes(full).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Link blocked.");
            } catch(FileNotFoundException) {} catch(DirectoryNotFoundException) {}
        }
        return full;
    }
    static string Clip(string s)=>s.Length>16000?s[..16000]+"\n[truncated]":s;
    public async Task<string> Execute(string name,JsonObject args,bool auto,CancellationToken ct,Action<object>? observe=null)
    {
        ct.ThrowIfCancellationRequested();
        string S(string key)=>args[key]?.GetValue<string>()??throw new ArgumentException("Missing "+key);
        if(name=="internet_check")return await InternetCheck.RunAsync(ct);
        if(name=="powershell_self_check")return await SelfCheck(ct);
        if(name=="run_powershell")return await RunChecked(S("command"),args["timeout_sec"]?.GetValue<int>()??30,auto,ct);
        string file=Resolve(args["path"]?.GetValue<string>()??".");
        if(name is "list_directory" or "search_files"){
            string query=name=="search_files"?S("query"):"";
            var options=new EnumerationOptions {RecurseSubdirectories=name=="search_files",MaxRecursionDepth=12,
                AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=true};
            var entries=new List<string>();
            foreach(var item in Directory.EnumerateFileSystemEntries(file,"*",options).Take(20000)){
                ct.ThrowIfCancellationRequested();
                if(!Path.GetFileName(item).Contains(query,StringComparison.OrdinalIgnoreCase))continue;
                entries.Add(Path.GetRelativePath(root,item)+(Directory.Exists(item)?"/":""));
                if(entries.Count==250){entries.Add("[limit]");break;}
            }
            return Clip(JsonSerializer.Serialize(entries));
        }
        if(name is ("read_file" or "edit_file") && new FileInfo(file).Length>1_048_576)
            throw new IOException("File exceeds 1 MiB.");
        var before=name is "write_file" or "edit_file" or "read_file"?Outcome.FileStatus(file):null;
        if(name is "read_file" or "edit_file"){

            var text=await File.ReadAllTextAsync(file,new UTF8Encoding(false,true),ct);
            if(name=="read_file"){observe?.Invoke(Outcome.Compare(before!,Outcome.FileStatus(file)));return Clip(text);}
            string old=S("old_text");
            if(old.Length==0 || !text.Contains(old) || text.IndexOf(old,StringComparison.Ordinal)!=text.LastIndexOf(old,StringComparison.Ordinal))
                throw new IOException("Expected exactly one match.");
            args["content"]=text.Replace(old,S("new_text"));
        }
        if(name is not ("write_file" or "edit_file"))throw new ArgumentException("Unknown tool.");
        var data=S("content");
        if(Encoding.UTF8.GetByteCount(data)>1_048_576 || file==root)throw new IOException("Invalid file or size.");
        ct.ThrowIfCancellationRequested();
        string backup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EscapeReality",
            "work","patches",DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffffffZ")+"-"+Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(backup);
        var original=Path.Combine(backup,"original");
        if(before!.exists){
            File.Copy(file,original,false);
            if(Outcome.FileStatus(original)!=before)throw new IOException("File changed while preparing backup.");
        }
        File.WriteAllText(Path.Combine(backup,"manifest.json"),JsonSerializer.Serialize(new{path=file,before}));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            await File.WriteAllTextAsync(temp,data,ct);
            ct.ThrowIfCancellationRequested();
            if(Outcome.FileStatus(Resolve(S("path")))!=before)throw new IOException("File changed before commit.");
            File.Move(temp,file,true);
            var after=Outcome.FileStatus(file);
            bool verified=after.exists && after.sha256==Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(data)));
            observe?.Invoke(new{delta=Outcome.Compare(before,after),verified,backup});
            if(!verified)throw new IOException("Write verification failed. Backup: "+backup);
        } finally {if(File.Exists(temp)) File.Delete(temp);}
        return $"Saved {data.Length} characters to {Path.GetRelativePath(root,file)}";
    }

    internal async Task<string> Shell(string command,int timeout,bool auto,CancellationToken ct,string? extraPath=null)
    {
        if(command.Length is 0 or > 8000 || timeout is <1 or >120)throw new ArgumentException("Invalid command or timeout.");
        command=command.Trim();
        if(auto && !command.Equals("$PSVersionTable.PSVersion.ToString()",StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(command,@"\A(?:Get-Location|Get-Date|Get-ChildItem(?: -Name)?|Get-Process|Write-Output [a-z0-9 _.-]+|dotnet --(?:info|version)|git --version|node --version|python --version)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            throw new InvalidOperationException("Command outside the Full Auto allowlist. Use Ask to review it.");
        string[] candidates = new[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PowerShell","7","pwsh.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps","pwsh.exe"),
            Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe")
        };
        Process? launched=null;
        foreach(string executable in candidates.Where(File.Exists)){
        var start=new ProcessStartInfo(executable) { WorkingDirectory=root,CreateNoWindow=true,
            RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,UseShellExecute=false };
        if(extraPath!=null)start.Environment["PATH"]=extraPath+Path.PathSeparator+Environment.GetEnvironmentVariable("PATH");
        foreach(var arg in new[]{"-NoLogo","-NoProfile","-NonInteractive","-Command",command})start.ArgumentList.Add(arg);
        ct.ThrowIfCancellationRequested();
        try { launched=Process.Start(start); }
        catch(System.ComponentModel.Win32Exception ex) when(ex.NativeErrorCode is 2 or 3 or 193){continue;}
        if(launched!=null)break;
        }
        using var p=launched??throw new IOException("No working PowerShell launcher found.");
        p.StandardInput.Close();
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(timeout));
        static async Task<string> Pump(StreamReader r,CancellationToken token){
            var buf=new char[2048]; var s=new StringBuilder();
            try {
                while(await r.ReadAsync(buf.AsMemory(),token) is int n && n>0)
                    if(s.Length<8000)s.Append(buf,0,Math.Min(n,8000-s.Length));
            }catch(OperationCanceledException){}
            return s.ToString();
        }
        var stdout=Pump(p.StandardOutput,deadline.Token);
        var stderr=Pump(p.StandardError,deadline.Token);
        bool timedOut=false;
        try {await p.WaitForExitAsync(deadline.Token);await Task.WhenAll(stdout,stderr).WaitAsync(deadline.Token);}
        catch(OperationCanceledException){
            try { if(!p.HasExited)p.Kill(true); }catch(InvalidOperationException){}
            await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(4));
            ct.ThrowIfCancellationRequested();timedOut=true;
        }
        return JsonSerializer.Serialize(new {exit_code=p.ExitCode,stdout=await stdout,stderr=await stderr,timed_out=timedOut});
    }
}
