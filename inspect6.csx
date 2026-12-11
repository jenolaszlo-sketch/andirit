#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;

var allTypes = Assembly.Load("ModelContextProtocol").GetTypes();
var callToolResultTypes = allTypes.Where(t => t.Name.Contains("CallToolResult", StringComparison.OrdinalIgnoreCase));
Console.WriteLine("=== CallToolResult types ===");
foreach (var t in callToolResultTypes)
{
    Console.WriteLine($"  {t.Namespace}.{t.Name}");
}

var contentTypes = allTypes.Where(t => t.Name == "Content");
Console.WriteLine("\n=== Content types ===");
foreach (var t in contentTypes)
{
    Console.WriteLine($"  {t.Namespace}.{t.Name}");
}