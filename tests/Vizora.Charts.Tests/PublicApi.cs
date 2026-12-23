using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    // --api [directory holding the three DLLs]. Include protected extension points.
    private static void PublicApi(string[] args)
    {
        var folder = args.Length > 1 ? Path.GetFullPath(args[1]) : AppDomain.CurrentDomain.BaseDirectory;
        foreach (var name in new[] { "Core", "WinForms", "Wpf" })
        {
            var assembly = Assembly.LoadFile(Path.Combine(folder, "Vizora.Charts." + name + ".dll"));
            foreach (var t in assembly.GetExportedTypes().OrderBy(t => t.FullName, StringComparer.Ordinal))
            {
                Console.WriteLine($"{t.FullName} : {t.BaseType} {string.Join(",", t.GetInterfaces().Select(i => i.FullName).OrderBy(n => n, StringComparer.Ordinal))}".TrimEnd());
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
                var methods = t.GetMethods(flags).Cast<MethodBase>().Concat(t.GetConstructors(flags))
                    .Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly)
                    .Select(m => $"{(m.IsPublic ? "public" : "protected")} {(m.IsStatic ? "static " : "")}{(m.IsAbstract ? "abstract " : m.IsVirtual ? "virtual " : "")}{m}");
                var fields = t.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly)
                    .Select(f => $"{(f.IsPublic ? "public" : "protected")} {(f.IsStatic ? "static " : "")}{f}{(f.IsLiteral ? " = " + f.GetRawConstantValue() : "")}");
                foreach (var member in methods.Concat(fields).OrderBy(n => n, StringComparer.Ordinal))
                {
                    Console.WriteLine(t.FullName + " " + member);
                }
            }
        }
    }
}
