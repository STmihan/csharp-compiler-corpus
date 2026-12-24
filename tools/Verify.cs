// Loads an assembly, reads every type and method in it, and has the runtime compile each method that
// is not generic: metadata that does not load and IL that it refuses are reported.
// With `--trace` each method is named before it is compiled, for one that takes the runtime down.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

static class Verify
{
    const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
        | BindingFlags.Instance | BindingFlags.Static;

    static int Main(string[] args)
    {
        var failures = new List<string>();
        bool trace = args.Contains("--trace");
        Assembly assembly = Assembly.LoadFrom(args[0]);
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException error)
        {
            types = error.Types.Where(type => type != null).ToArray();
            failures.AddRange(error.LoaderExceptions.Select(inner => "type: " + FirstLine(inner)));
        }

        int compiled = 0;
        foreach (Type type in types)
        {
            MethodBase[] methods;
            try
            {
                methods = type.GetMethods(Declared).Concat<MethodBase>(type.GetConstructors(Declared)).ToArray();
            }
            catch (Exception error)
            {
                failures.Add(type.FullName + ": " + FirstLine(error));
                continue;
            }

            foreach (MethodBase method in methods)
            {
                // The runtime writes the methods of a delegate itself.
                bool hasBody = (method.MethodImplementationFlags & MethodImplAttributes.CodeTypeMask) == MethodImplAttributes.IL;
                if (type.ContainsGenericParameters || method.ContainsGenericParameters || method.IsAbstract || !hasBody)
                {
                    continue;
                }

                if (trace)
                {
                    Console.WriteLine(type.FullName + "." + method);
                }

                try
                {
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
                    compiled++;
                }
                catch (Exception error)
                {
                    failures.Add(type.FullName + "." + method.Name + ": " + FirstLine(error));
                }
            }
        }

        failures.Sort(StringComparer.Ordinal);
        foreach (string failure in failures)
        {
            Console.WriteLine(failure);
        }

        Console.Error.WriteLine($"{types.Length} types, {compiled} methods compiled, {failures.Count} failures");
        return 0;
    }

    static string FirstLine(Exception error) =>
        error.GetType().Name + ": " + new StringReader(error.Message).ReadLine();
}
