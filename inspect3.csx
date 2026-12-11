#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;
using ModelContextProtocol.Server;

var factoryType = typeof(McpServerFactory);
Console.WriteLine("=== McpServerFactory methods ===");
foreach (var m in factoryType.GetMethods(BindingFlags.Public | BindingFlags.Static))
{
    Console.WriteLine($"  {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}

var serverOptionsType = typeof(McpServerOptions);
Console.WriteLine("\n=== McpServerOptions properties ===");
foreach (var prop in serverOptionsType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

var serverPrimitiveType = typeof(IMcpServerPrimitive);
Console.WriteLine("\n=== IMcpServerPrimitive ===");
foreach (var m in serverPrimitiveType.GetMethods())
{
    Console.WriteLine($"  {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}

var serverType = typeof(IMcpServer);
Console.WriteLine("\n=== IMcpServer ===");
foreach (var m in serverType.GetMethods())
{
    Console.WriteLine($"  {m.Name}({string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}