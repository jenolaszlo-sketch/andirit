#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;
using ModelContextProtocol.Protocol.Types;

var toolType = typeof(Tool);
Console.WriteLine("=== Tool properties ===");
foreach (var prop in toolType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

var toolAnnotationsType = typeof(ToolAnnotations);
Console.WriteLine("\n=== ToolAnnotations properties ===");
foreach (var prop in toolAnnotationsType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

// Check for schema types
var allTypes = Assembly.Load("ModelContextProtocol").GetTypes();
var schemaTypes = allTypes.Where(t => t.Name.Contains("Schema", StringComparison.OrdinalIgnoreCase) || t.Name.Contains("Json", StringComparison.OrdinalIgnoreCase));
Console.WriteLine("\n=== Schema/JSON related types ===");
foreach (var t in schemaTypes)
{
    Console.WriteLine($"  {t.Namespace}.{t.Name}");
}