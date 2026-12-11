#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;
using ModelContextProtocol.Server;

var extensionsType = typeof(McpServerExtensions);
Console.WriteLine("=== McpServerExtensions methods ===");
foreach (var m in extensionsType.GetMethods(BindingFlags.Public | BindingFlags.Static))
{
    Console.WriteLine($"  {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}

// Check all transport types
var allTypes = Assembly.Load("ModelContextProtocol").GetTypes();
var transportTypes = allTypes.Where(t => t.Name.Contains("Transport", StringComparison.OrdinalIgnoreCase));
Console.WriteLine("\n=== Transport types ===");
foreach (var t in transportTypes)
{
    Console.WriteLine($"  {t.Namespace}.{t.Name}");
    foreach (var ctor in t.GetConstructors())
    {
        Console.WriteLine($"    Constructor({string.Join(", ", ctor.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
    }
}