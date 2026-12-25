using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text.RegularExpressions;

namespace EscapeReality.Agent;

public sealed class RunJournal
{
    static readonly string FilePath=Path.Combine(Path.GetDirectoryName(Audit.Dir)!,"runs.jsonl");
    static readonly object Gate=new();
    public sealed record Summary(string id,string? parent,string? earlier,string goal,DateTimeOffset at,string outcome,int limit,string? engine=null);
    readonly Summary run;
    readonly List<object> events=new();
    readonly StringBuilder tokens=new();
    public RunJournal(string id,string? parent,string? earlier,string goal,int limit,string engine="ollama")
    {
        run=new(id,parent,earlier,goal,DateTimeOffset.Now,"running",limit,engine);
    }
    public void Record(string channel,object? value){
        if(channel=="token"){tokens.Append(value);return;}
        if(channel=="answer"){value=tokens.Length>0?tokens.ToString():value;tokens.Clear();}
        if(channel is "answer" or "tool" or "result" or "artifact" or "note" or "error")
            events.Add(new {channel,value});
    }
    public void Finish(string outcome){
        if(tokens.Length>0)events.Add(new {channel="answer",value=tokens.ToString()});
        string data=JsonSerializer.Serialize(new {run=run with {outcome=outcome},events});
        lock(Gate){
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.AppendAllText(FilePath,data+Environment.NewLine);
        }
    }
    static IEnumerable<JsonElement> Rows(){
        if(!File.Exists(FilePath))yield break;
        foreach(var line in File.ReadLines(FilePath)){
            JsonElement row;
            try { row=JsonSerializer.Deserialize<JsonElement>(line); }
            catch(JsonException){continue;}
            if(row.ValueKind==JsonValueKind.Object && row.TryGetProperty("run",out _))yield return row;
        }
    }
    public static Summary[] List(){
        lock(Gate)return Rows().Select(row=>row.GetProperty("run").Deserialize<Summary>()!).Reverse().ToArray();
    }
    public static object Load(string id){
        lock(Gate){
            var chain=new List<JsonElement>();
            var rows=Rows().ToDictionary(x=>x.GetProperty("run").GetProperty("id").GetString()!);
            while(rows.Remove(id,out var row)){
                chain.Add(row);
                id=row.GetProperty("run").GetProperty("parent").GetString()??"";
            }
            chain.Reverse();
            return chain;
        }
    }
    public static string Image(string key,bool thumb){
        if(!Regex.IsMatch(key,@"\A[0-9]{8}T[0-9]{9,13}Z\z"))throw new IOException("Invalid capture key.");
        string file=Path.Combine(Audit.Dir,key+".png");
        if(!thumb)return Convert.ToBase64String(File.ReadAllBytes(file));
        using var source=new Bitmap(file);
        using var preview=new Bitmap(source,260,Math.Max(1,260*source.Height/source.Width));
        using var stream=new MemoryStream();
        preview.Save(stream,ImageFormat.Png);
        return Convert.ToBase64String(stream.ToArray());
    }
    public static string Hash(byte[] png){
        using var stream=new MemoryStream(png);
        using var image=new Bitmap(stream);
        using var tiny=new Bitmap(image,9,8);
        ulong bits=0;int sum=0;
        for(int y=0;y<8;y++)for(int x=0;x<8;x++){
            int Lum(int i){var c=tiny.GetPixel(i,y);return (299*c.R+587*c.G+114*c.B)/1000;}
            int level=Lum(x);
            sum+=level;
            bits=(bits<<1)|(level>Lum(x+1)?1UL:0UL);
        }
        return $"{bits:x16}-{sum/64}";
    }
}
