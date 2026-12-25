using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

namespace EscapeReality.Agent;

public static class InternetCheck
{
    public static bool Matches(string goal) => Regex.IsMatch(goal.Trim(),
        @"^(?:please )?(?:check|test|diagnose) (?:my |the )?internet(?: connection| connectivity)?(?: out)?[.!?]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static async Task<string> RunAsync(CancellationToken token)
    {
        using var client = new HttpClient(new HttpClientHandler {
            AllowAutoRedirect = false, UseCookies = false
        }) { Timeout = Timeout.InfiniteTimeSpan };
        async Task<(bool Ok,string Detail)> Probe(string host)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var timer = Stopwatch.StartNew();
            string stage = "DNS";
            try {
                var addresses = await Dns.GetHostAddressesAsync(host,timeout.Token);
                if(addresses.Length==0)return (false,host+" — no DNS records");
                var dns = timer.ElapsedMilliseconds;
                stage = "HTTPS";
                using var response = await client.GetAsync("https://"+host+"/",HttpCompletionOption.ResponseHeadersRead,timeout.Token);
                var code = (int)response.StatusCode;
                return (code is >=200 and <400,$"{host} — DNS {dns} ms · HTTP {code} · {timer.ElapsedMilliseconds} ms total");
            } catch(OperationCanceledException) when(!token.IsCancellationRequested) {
                return (false,$"{host} — {stage} timed out after 10 s");
            } catch(Exception e) when(e is HttpRequestException or System.Net.Sockets.SocketException) {
                return (false,$"{host} — {stage} failed ({e.GetType().Name})");
            }
        }
        var results = await Task.WhenAll(new[]{"www.cloudflare.com","www.microsoft.com","www.google.com"}.Select(Probe));
        token.ThrowIfCancellationRequested();
        int ok = results.Count(r=>r.Ok);
        var headline = ok==0?"No successful HTTPS checks":ok==results.Length?"Internet reachable":"Internet reachable with some failed checks";
        return $"{headline} ({ok}/{results.Length}). Network interface available: {NetworkInterface.GetIsNetworkAvailable()}.\n\n"+
            string.Join("\n",results.Select(r=>r.Detail))+"\n\nThese checks measure response time, not download speed. No settings changed.";
    }
}

internal sealed class InternetTool : IAgentTool
{
    public string? Review(Step step)=>null;
    public async Task<ToolResult> ExecuteAsync(Step step,CancellationToken ct){
        if(step.operation!="check")return new(false,"Expected check.");
        return new(true,await InternetCheck.RunAsync(ct),"DNS and HTTPS probes completed");
    }
}
