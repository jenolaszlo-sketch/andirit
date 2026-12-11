#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;

var allTypes = Assembly.Load("ModelContextProtocol").GetTypes();

// Find types related to tool results
var toolResultTypes = allTypes.Where(t => t.Name.Contains("Tool") && (t.Name.Contains("Result") || t.Name.Contains("Response")));
Console.WriteLine("=== Tool result/response types ===");
foreach (var t in toolResultTypes)
{
    Console.WriteLine($"  {t.Namespace}.{t.Name}");
}

// Check IMcpServer methods
var serverType = typeof(ModelContextProtocol.Server.IMcpServer);
Console.WriteLine("\n=== IMcpServer methods ===");
foreach (var m in serverType.GetMethods())
{
    Console.WriteLine($"  {m.ReturnType.Name} {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}

// Check McpServerExtensions
var extensionsType = typeof(ModelContextProtocol.Server.McpServerExtensions);
Console.WriteLine("\n=== McpServerExtensions methods ===");
foreach (var m in extensionsType.GetMethods(BindingFlags.Public | BindingFlags.Static))
{
    Console.WriteLine($"  {m.ReturnType.Name} {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}