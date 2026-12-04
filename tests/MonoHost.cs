using System;
using System.IO;
using System.Runtime.InteropServices;

internal static class MonoHost
{
    private const string MonoLibrary = "mono-2.0-bdwgc.dll";

    [DllImport("kernel32", SetLastError = true)]
    private static extern bool SetDllDirectory(string path);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern void mono_set_assemblies_path(string path);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern void mono_set_dirs(string libDir, string configDir);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mono_jit_init_version(string name, string version);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mono_domain_assembly_open(IntPtr domain, string assemblyPath);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern int mono_jit_exec(IntPtr domain, IntPtr assembly, int argc, string[] argv);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mono_assembly_get_image(IntPtr assembly);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mono_class_from_name(IntPtr image, string nameSpace, string name);

    [DllImport(MonoLibrary, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mono_class_get_method_from_name(IntPtr monoClass, string name, int parameterCount);

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Expected the SPT install root");
            return 2;
        }

        string gameRoot = args[0];
        string monoRoot = Path.Combine(gameRoot, "MonoBleedingEdge");
        string managed = Path.Combine(gameRoot, "EscapeFromTarkov_Data", "Managed");
        string bepinex = Path.Combine(gameRoot, "BepInEx", "core");
        if (!SetDllDirectory(Path.Combine(monoRoot, "EmbedRuntime")))
            throw new InvalidOperationException("Could not select Unity's Mono runtime");
        mono_set_dirs(managed, Path.Combine(monoRoot, "etc"));
        mono_set_assemblies_path(managed + Path.PathSeparator + bepinex);

        IntPtr domain = mono_jit_init_version("ItemIconPatchSmokeTest", "v4.0.30319");
        Console.WriteLine("Native Mono domain created: " + (domain != IntPtr.Zero));
        if (domain == IntPtr.Zero)
            return 1;

        IntPtr assembly = mono_domain_assembly_open(domain, Path.Combine(managed, "Assembly-CSharp.dll"));
        if (assembly == IntPtr.Zero)
            throw new InvalidOperationException("Native Mono could not open Assembly-CSharp.dll");

        IntPtr image = mono_assembly_get_image(assembly);
        IntPtr itemIconCreator = mono_class_from_name(image, "", "ItemIconCreator");
        IntPtr getter = mono_class_get_method_from_name(itemIconCreator, "GetItemIcon", 3);
        Console.WriteLine("Native Mono found ItemIconCreator.GetItemIcon: " + (getter != IntPtr.Zero));

        if (args.Length >= 2)
        {
            IntPtr testAssembly = mono_domain_assembly_open(domain, Path.GetFullPath(args[1]));
            if (testAssembly == IntPtr.Zero)
                throw new InvalidOperationException("Native Mono could not open smoke-test assembly");
            string[] monoArgs = new string[args.Length - 1];
            Array.Copy(args, 1, monoArgs, 0, monoArgs.Length);
            return mono_jit_exec(domain, testAssembly, monoArgs.Length, monoArgs);
        }

        return getter == IntPtr.Zero ? 1 : 0;
    }
}
