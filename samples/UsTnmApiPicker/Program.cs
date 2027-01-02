using System.Net;
using System.Text;
using System.Text.Json;
using TheSingularityWorkshop.FSM_REST;

const string apiName = "USGS The National Map (TNM) Access";
const string apiBase = "https://tnmaccess.nationalmap.gov/";
const string fixtureJson = """
{
  "total": 1,
  "items": [
    {
      "title": "Illustrative lidar catalogue record",
      "format": "LAZ",
      "source": "Offline fixture only"
    }
  ]
}
""";

var live = args.Contains("--live", StringComparer.OrdinalIgnoreCase);
var operation = new RestOperationDescriptor(
    "GET",
    "/api/v1/products",
    "tnm.searchProducts",
    "Search elevation and lidar products",
    "Search the USGS TNM product catalogue by bounding box and dataset.",
    [
        new RestParameterDescriptor("bbox", "query", true, "string", null, "west,south,east,north in decimal degrees."),
        new RestParameterDescriptor("datasets", "query", true, "string", null, "TNM dataset name."),
        new RestParameterDescriptor("prodFormats", "query", true, "string", null, "Requested product formats."),
        new RestParameterDescriptor("max", "query", true, "integer", null, "Maximum records, bounded to 10 for this proof."),
        new RestParameterDescriptor("outputFormat", "query", true, "string", null, "Response format.")
    ],
    null,
    [new RestResponseDescriptor("200", "Catalogue search response.", ["application/json"], "object", null)]);

var values = new Dictionary<string, string?>
{
    // A bounded Seattle / Elliott Bay discovery window. This is a catalogue query,
    // not a claim that a matching lidar tile exists within the box.
    ["bbox"] = "-122.36,47.58,-122.34,47.60",
    ["datasets"] = "Lidar Point Cloud (LPC)",
    ["prodFormats"] = "LAS,LAZ",
    ["max"] = "10",
    ["outputFormat"] = "JSON"
};

using var client = new HttpClient(live ? new SocketsHttpHandler() : new FixtureHandler(fixtureJson))
{
    Timeout = TimeSpan.FromSeconds(35)
};
client.DefaultRequestHeaders.UserAgent.ParseAdd("TheSingularityWorkshop.FSM_REST.ApiPicker/1.0");
IRestTransport transport = new HttpClientRestTransport(client);

Console.WriteLine($"Selected API: {apiName}");
Console.WriteLine($"Operation: {operation.OperationId} — {operation.Method} {operation.Path}");
Console.WriteLine($"Execution mode: {(live ? "LIVE NETWORK" : "OFFLINE FIXTURE")}");
Console.WriteLine("Request construction and transport are performed by FSM_REST.");

RestResponse response;
const int maximumAttempts = 3;
for (var attempt = 1; ; attempt++)
{
    response = await RestOperationExecutor.ExecuteAsync(
        operation,
        new Uri(apiBase),
        transport,
        values);

    var transient = response.StatusCode is 408 or 502 or 503 or 504;
    if (!live || !transient || attempt >= maximumAttempts)
        break;

    Console.WriteLine($"Transient upstream HTTP {(int)response.StatusCode}; retrying safe GET ({attempt}/{maximumAttempts - 1})...");
    await Task.Delay(TimeSpan.FromSeconds(attempt * 2));
}

Console.WriteLine($"HTTP: {(int)response.StatusCode} {response.ReasonPhrase}");
if (!response.IsSuccessStatusCode)
{
    Console.Error.WriteLine(response.Body);
    return 1;
}

using var document = JsonDocument.Parse(response.Body);
var root = document.RootElement;
var items = TryGetItems(root);
Console.WriteLine($"JSON root: {root.ValueKind}");
Console.WriteLine($"Catalogue records returned: {(items?.GetArrayLength() ?? 0)}");
if (root.ValueKind == JsonValueKind.Object)
{
    var total = FirstDisplay(root, "total", "totalCount", "count");
    if (total is not null) Console.WriteLine($"Catalogue total reported by source: {total}");
}

if (items is { } records)
{
    var index = 0;
    foreach (var item in records.EnumerateArray())
    {
        index++;
        var title = FirstString(item, "title", "name", "dataset");
        var format = FirstString(item, "format", "formatName", "productFormat");
        var id = FirstDisplay(item, "sourceId", "productId", "id");
        var size = FirstDisplay(item, "sizeInBytes", "size", "fileSize");
        var publication = FirstDisplay(item, "publicationDate", "dateCreated", "lastUpdated");
        var bounds = FirstDisplay(item, "boundingBox", "bbox", "extent");
        var download = FirstString(item, "downloadURL", "downloadUrl", "url");

        Console.WriteLine($"[{index}] {title ?? "(record without recognized title)"} | {format ?? "format not supplied"}");
        if (id is not null) Console.WriteLine($"    Product ID: {id}");
        if (size is not null) Console.WriteLine($"    Size: {size} bytes");
        if (publication is not null) Console.WriteLine($"    Publication: {publication}");
        if (bounds is not null) Console.WriteLine($"    Catalogue extent: {bounds}");
        if (download is not null) Console.WriteLine($"    Download URL: {download}");
    }
}

if (live)
{
    Console.WriteLine("LIVE PROOF: the selected USGS API returned a successful HTTP response and valid JSON through FSM_REST.");
}
else
{
    Console.WriteLine("FIXTURE PROOF: descriptor → binding → request factory → IRestTransport → response completed without network access.");
}

return 0;

static JsonElement? TryGetItems(JsonElement root)
{
    if (root.ValueKind == JsonValueKind.Array) return root;
    if (root.ValueKind != JsonValueKind.Object) return null;
    foreach (var name in new[] { "items", "products", "results", "data" })
        if (root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array)
            return value;
    return null;
}

static string? FirstString(JsonElement element, params string[] names)
{
    if (element.ValueKind != JsonValueKind.Object) return null;
    foreach (var name in names)
        if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            return value.GetString();
    return null;
}

static string? FirstDisplay(JsonElement element, params string[] names)
{
    if (element.ValueKind != JsonValueKind.Object) return null;
    foreach (var name in names)
    {
        if (!element.TryGetProperty(name, out var value) ||
            value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            continue;

        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : value.GetRawText();
    }

    return null;
}

internal sealed class FixtureHandler(string json) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get ||
            request.RequestUri?.Host != "tnmaccess.nationalmap.gov" ||
            request.RequestUri?.AbsolutePath != "/api/v1/products" ||
            !request.RequestUri.Query.Contains("datasets=", StringComparison.Ordinal))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
    }
}
