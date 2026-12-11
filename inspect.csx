#r "nuget: ModelContextProtocol,0.1.0-preview.5"

using System.Reflection;

var asm = Assembly.Load("ModelContextProtocol");
var types = asm.GetTypes()
    .Where(t => t.IsPublic)
    .OrderBy(t => t.Namespace)
    .ThenBy(t => t.Name)
    .ToList();

foreach (var t in types)
{
    Console.WriteLine($"{t.Namespace}.{t.Name}");
}