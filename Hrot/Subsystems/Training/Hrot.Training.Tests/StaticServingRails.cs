using System.Net;
using System.Net.Http.Headers;
using Hrot.Training.Contracts;
using Hrot.Training.Http;
using Hrot.Training.Testing;

namespace Hrot.Training.Tests;

/// <summary>⭐ CE-4753 B (§37 WA-3) — the host serves the published web app: static files with their MIME types, a <c>.br</c> sibling with <c>Content-Encoding</c> when the request accepts it,
/// and <c>index.html</c> for any non-API GET (the SPA fallback). A host without a web root serves none of it.</summary>
public sealed class StaticServingRails : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "hrot-web-" + Guid.NewGuid().ToString("N"));
    private readonly List<IDisposable> _hosts = new();

    public StaticServingRails()
    {
        Directory.CreateDirectory(Path.Combine(_root, "_framework"));
        File.WriteAllText(Path.Combine(_root, "index.html"), "<html>INDEX</html>");
        File.WriteAllText(Path.Combine(_root, "app.css"), "body{}");
        File.WriteAllBytes(Path.Combine(_root, "_framework", "dotnet.wasm"), new byte[] { 0, 0x61, 0x73, 0x6d });
        File.WriteAllBytes(Path.Combine(_root, "_framework", "dotnet.wasm.br"), new byte[] { 9, 9, 9 });   // stand-in for the brotli body: the host must send it AS IS
    }

    public void Dispose() { foreach (var h in _hosts) h.Dispose(); try { Directory.Delete(_root, true); } catch (IOException) { } }

    private (HttpClient Http, string Prefix) Serve(string? webRoot)
    {
        var svc = new FakeTrainingService(new FakeClock(), new FakeSeed(Array.Empty<FakeTrainee>(), Array.Empty<FakeStation>(), Array.Empty<FakeReplica>()));
        string prefix = HttpKit.FreePrefix();
        var host = new TrainingHttpHost(svc, prefix, webRoot: webRoot);
        host.Start();
        _hosts.Add(host);
        // AutomaticDecompression off: the rail reads the bytes and the header the host sent
        return (new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.None }), prefix);
    }

    [Fact]
    public async Task Static_ServesFilesWithTheirMimeTypes()
    {
        var (http, p) = Serve(_root);
        var css = await http.GetAsync(p + "app.css");
        Assert.Equal(HttpStatusCode.OK, css.StatusCode);
        Assert.Equal("text/css", css.Content.Headers.ContentType!.MediaType);
        Assert.Equal("body{}", await css.Content.ReadAsStringAsync());
        var wasm = await http.GetAsync(p + "_framework/dotnet.wasm");
        Assert.Equal("application/wasm", wasm.Content.Headers.ContentType!.MediaType);
        Assert.Equal(new byte[] { 0, 0x61, 0x73, 0x6d }, await wasm.Content.ReadAsByteArrayAsync());   // no br asked ⇒ the plain file
        Assert.Empty(wasm.Content.Headers.ContentEncoding);
        Assert.Equal("text/html", (await http.GetAsync(p)).Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Static_Brotli_ServedWithContentEncodingWhenAccepted()
    {
        var (http, p) = Serve(_root);
        var req = new HttpRequestMessage(HttpMethod.Get, p + "_framework/dotnet.wasm");
        req.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip")); req.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        var r = await http.SendAsync(req);
        Assert.Equal(new[] { "br" }, r.Content.Headers.ContentEncoding.ToArray());
        Assert.Equal("application/wasm", r.Content.Headers.ContentType!.MediaType);                       // the type of the file, not of the .br
        Assert.Equal(new byte[] { 9, 9, 9 }, await r.Content.ReadAsByteArrayAsync());
        var noSibling = new HttpRequestMessage(HttpMethod.Get, p + "app.css"); noSibling.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        Assert.Empty((await http.SendAsync(noSibling)).Content.Headers.ContentEncoding);                   // no .br sibling ⇒ plain
    }

    /// <summary>🔴 Red-proof (compiles): dropping the fallback (a 404 for an unknown path) ⇒ a deep link reloads to a 404 ⇒ red.</summary>
    [Fact]
    public async Task Static_SpaFallback_ServesIndexForAPageRoute_ButNotForApiOrMissingAssets()
    {
        var (http, p) = Serve(_root);
        var deep = await http.GetAsync(p + "trainees/dev-trainee-1");
        Assert.Equal(HttpStatusCode.OK, deep.StatusCode);
        Assert.Equal("<html>INDEX</html>", await deep.Content.ReadAsStringAsync());
        Assert.Equal("<html>INDEX</html>", await (await http.GetAsync(p + "units/2nd%20Company")).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(p + "api/v1/nothing")).StatusCode);       // an API path is never the page
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(p + "missing.js")).StatusCode);            // a missing asset is a 404, not index.html
    }

    [Fact]
    public async Task Static_NoWebRoot_ServesNothing()
    {
        var (http, p) = Serve(null);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(p)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(p + "app.css")).StatusCode);
    }

    [Fact]
    public async Task Static_ApiStillWorksBesideTheApp()
    {
        var (http, p) = Serve(_root);
        var r = await new HttpTrainingServiceClient(new Uri(p), http).LogInAsync("X", "0", "none");
        Assert.False(r.Ok);
        Assert.Equal(RefusalCode.UnknownStation, r.Refusal!.Code);                                          // answered by the SERVICE, over the same host
    }
}
