using TheSingularityWorkshop.FSM_REST.OpenApi;

var cataloguePath = Path.Combine(AppContext.BaseDirectory, "providers.json");
var catalogue = RestApiProviderCatalog.Load(await File.ReadAllTextAsync(cataloguePath));
var providerId = ReadOption(args, "--provider");
var searchText = ReadOption(args, "--search");
var category = ReadOption(args, "--category");
var tags = ReadOption(args, "--tag")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
var connect = args.Contains("--connect", StringComparer.OrdinalIgnoreCase);

Console.WriteLine("FSM_REST — API provider picker");
Console.WriteLine();

if (providerId is null)
{
    var matches = catalogue.Find(searchText, category, tags);
    Console.WriteLine("Matching providers:");
    foreach (var provider in matches)
        Console.WriteLine($"  {provider.Id,-16} {provider.Name} [{provider.Kind}] ({provider.Category ?? "uncategorized"})");
    if (matches.Count == 0)
        Console.WriteLine("  No providers matched the supplied filters.");
    Console.WriteLine();
    Console.WriteLine("Filter with --search <text>, --category <category>, and/or --tag <tag1,tag2>.");
    Console.WriteLine("Choose an OpenAPI provider with --provider <id>. Add --connect to retrieve its definition.");
    return 0;
}

if (!catalogue.TryGet(providerId, out var selected))
{
    Console.Error.WriteLine($"Provider '{providerId}' is not in the catalogue.");
    return 2;
}

Console.WriteLine($"Selected: {selected!.Name}");
Console.WriteLine(selected.Description);
Console.WriteLine($"Category: {selected.Category ?? "uncategorized"}");
Console.WriteLine($"Tags: {string.Join(", ", selected.Tags)}");

if (selected.Kind == RestApiProviderKind.Descriptors)
{
    Console.WriteLine();
    Console.WriteLine("This provider uses host-owned operation descriptors; its adapter is not part of this generic OpenAPI picker.");
    Console.WriteLine($"Configured base URI: {selected.BaseUri}");
    Console.WriteLine("Use the USGS TNM adapter proof in samples/UsTnmApiPicker for the currently wired descriptor-backed provider.");
    return 0;
}

Console.WriteLine($"OpenAPI definition: {selected.OpenApiDefinitionUri}");
if (!connect)
{
    Console.WriteLine("No network request made. Pass --connect to download and inspect the OpenAPI definition.");
    return 0;
}

using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
client.DefaultRequestHeaders.UserAgent.ParseAdd("TheSingularityWorkshop.FSM_REST.ProviderCatalogue/1.0");
var connection = await OpenApiRestApiConnection.ConnectAsync(selected.OpenApiDefinitionUri!, client);

Console.WriteLine();
Console.WriteLine($"API: {connection.Api.Title} ({connection.Api.Version})");
Console.WriteLine($"Server: {connection.BaseUri}");
Console.WriteLine($"Discovered operations: {connection.Api.OperationCount}");
foreach (var operation in connection.Api.Operations.OrderBy(value => value.Path).ThenBy(value => value.Method))
{
    var summary = string.IsNullOrWhiteSpace(operation.Summary) ? operation.OperationId : operation.Summary;
    Console.WriteLine($"  {operation.Method,-7} {operation.Path,-44} {summary}");
}

if (connection.Warnings.Count > 0)
{
    Console.WriteLine();
    Console.WriteLine("Import fidelity warnings:");
    foreach (var warning in connection.Warnings)
        Console.WriteLine($"  - {warning}");
}

Console.WriteLine();
Console.WriteLine("Discovery only: no operation was executed and no credentials were supplied.");
return 0;

static string? ReadOption(string[] arguments, string option)
{
    for (var index = 0; index < arguments.Length - 1; index++)
        if (string.Equals(arguments[index], option, StringComparison.OrdinalIgnoreCase))
            return arguments[index + 1];
    return null;
}
