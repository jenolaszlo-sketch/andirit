#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;

var callToolResponseType = typeof(ModelContextProtocol.Protocol.Types.CallToolResponse);
Console.WriteLine("=== CallToolResponse properties ===");
foreach (var prop in callToolResponseType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

var contentType = typeof(ModelContextProtocol.Protocol.Types.Content);
Console.WriteLine("\n=== Content properties ===");
foreach (var prop in contentType.GetProperties())
{
    Console.WriteLine($"  {prop.Name}: {prop.PropertyType.Name}");
}

// Check constructors
Console.WriteLine("\n=== CallToolResponse constructors ===");
foreach (var ctor in callToolResponseType.GetConstructors())
{
    Console.WriteLine($"  Constructor({string.Join(", ", ctor.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}

Console.WriteLine("\n=== Content constructors ===");
foreach (var ctor in contentType.GetConstructors())
{
    Console.WriteLine($"  Constructor({string.Join(", ", ctor.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"))})");
}