#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;
using ModelContextProtocol.Server;

var handlersType = typeof(McpServerHandlers);
Console.WriteLine("=== McpServerHandlers ===");
foreach (var m in handlersType.GetMethods(BindingFlags.Public | BindingFlags.Static))
{
    Console.WriteLine($"  {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}

var toolAttrType = typeof(McpServerToolAttribute);
Console.WriteLine("\n=== McpServerToolAttribute ===");
foreach (var ctor in toolAttrType.GetConstructors())
{
    Console.WriteLine($"  Constructor({string.Join(", ", ctor.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}
foreach (var prop in toolAttrType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

var toolType = typeof(McpServerTool);
Console.WriteLine("\n=== McpServerTool ===");
foreach (var prop in toolType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

var toolCreateOptionsType = typeof(McpServerToolCreateOptions);
Console.WriteLine("\n=== McpServerToolCreateOptions ===");
foreach (var prop in toolCreateOptionsType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

var delegatingToolType = typeof(DelegatingMcpServerTool);
Console.WriteLine("\n=== DelegatingMcpServerTool ===");
foreach (var ctor in delegatingToolType.GetConstructors())
{
    Console.WriteLine($"  Constructor({string.Join(", ", ctor.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}