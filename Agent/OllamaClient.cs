using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EscapeReality.Agent;

public sealed class OllamaClient : IDisposable
{
    public async Task<string[]> ModelsAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var tags = await _http.GetFromJsonAsync<JsonElement>(_baseUrl + "/api/tags", timeout.Token);
        return tags.GetProperty("models").EnumerateArray()
            .Select(m => m.GetProperty("name").GetString() ?? "").Where(n => n.Length > 0).Distinct().ToArray();
    }

    private readonly string _baseUrl;
    private readonly HttpClient _http;

    public OllamaClient(string? baseUrl = null, HttpClient? http = null)
    {
        _baseUrl = (baseUrl ?? Environment.GetEnvironmentVariable("ER_OLLAMA") ?? "http://127.0.0.1:11434").TrimEnd('/');
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(300) };
    }

    public async Task<JsonObject> ChatAsync(JsonArray messages, string model, int context, double temperature,
        Action<string> delta, CancellationToken token, bool allTools=false)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        var ct = timeout.Token;
        var goal=messages.LastOrDefault(m=>m?["role"]?.ToString()=="user" && m["images"]==null)?["content"]?.ToString()??"";
        using var req = new HttpRequestMessage(HttpMethod.Post, _baseUrl + "/api/chat") {
            Content = JsonContent.Create(new { model, messages, stream=true, think=false,
                tools=Tools.IsSelfCheck(goal)?Tools.Schemas().Where(t=>JsonSerializer.SerializeToElement(t).GetProperty("function").GetProperty("name").GetString()=="powershell_self_check").ToArray():Tools.Schemas(!allTools&&Tools.IsShellTask(goal)),options=new {num_ctx=context,temperature,num_predict=4096} })
        };
        using var resp = await _http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode) throw new IOException(await resp.Content.ReadAsStringAsync(ct));
        using var reader = new StreamReader(await resp.Content.ReadAsStreamAsync(ct));
        var calls=new JsonArray();
        var text=new StringBuilder();
        while(await reader.ReadLineAsync(ct).ConfigureAwait(false) is string line){
            if(string.IsNullOrWhiteSpace(line))continue;
            var chunk=JsonNode.Parse(line)!;
            if(chunk["error"] is JsonNode err)throw new IOException(err.ToString());
            var message=chunk["message"];
            if(message?["content"]?.GetValue<string>() is string part && part.Length>0){
                text.Append(part);delta(part);
            }
            if(message?["tool_calls"] is JsonArray list)
                foreach(var call in list){delta(call!.ToJsonString());calls.Add(call.DeepClone());}
            if(chunk["done"]?.GetValue<bool>()==true){
                if(chunk["done_reason"]?.ToString()=="length")throw new IOException("Incomplete model response.");
                var result=new JsonObject {["role"]="assistant",["content"]=text.ToString()};
                if(calls.Count>0)result["tool_calls"]=calls;
                else if(text.Length==0)throw new IOException("Empty model response.");
                return result;
            }
        }
        throw new IOException("Incomplete Ollama stream.");
    }

    public void Dispose() => _http.Dispose();
}
