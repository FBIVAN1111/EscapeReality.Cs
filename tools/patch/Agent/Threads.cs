using System.IO;
using System.Text.Json.Nodes;

namespace EscapeReality.Agent;
public static class Threads
{
    private static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EscapeReality");
    private static readonly string Folder=Path.Combine(Home,"threads");
    public static string DefaultWorkspace=>Directory.CreateDirectory(Path.Combine(Home,"workspace")).FullName;
    private static string Config=>Path.Combine(Home,"config.json");
    private static string FileName(string id)=>Path.Combine(Folder,Guid.Parse(id).ToString("N")+".json");
    private static void Save(string path,JsonNode data){
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp=path+".tmp";
        File.WriteAllText(temp,data.ToJsonString());
        File.Move(temp,path,true);
    }
    public static JsonNode? Settings()=>File.Exists(Config)?JsonNode.Parse(File.ReadAllText(Config)):null;
    public static void Settings(object settings){
        var next=System.Text.Json.JsonSerializer.SerializeToNode(settings)!.AsObject();
        if(Settings()?["autonomy"] is JsonNode value)next["autonomy"]=value.DeepClone();
        Save(Config,next);
    }
    public static JsonArray Read(string id){
        var path=FileName(id);
        return File.Exists(path)?JsonNode.Parse(File.ReadAllText(path))!.AsArray():new JsonArray();
    }
    public static void Write(string id,JsonArray messages)=>Save(FileName(id),messages);
    public static object[] List(){
        Directory.CreateDirectory(Folder);
        return Directory.EnumerateFiles(Folder,"*.json").OrderByDescending(File.GetLastWriteTimeUtc).Take(100)
            .Select(path=>{
                var id=Path.GetFileNameWithoutExtension(path);
                var title=Read(id).FirstOrDefault()?["content"]?.ToString()??id;
                return (object)new{id,title=title[..Math.Min(title.Length,64)]};
            }).ToArray();
    }
}
