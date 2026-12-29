// Checks that everything the mod patches or reads privately still exists in the game.
// Runs on Mono, like the game.
// Usage: mono ContractCheck <MimesisInfection.dll> <game Managed folder> <MelonLoader net35 folder>
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

if (args.Length != 3) { Console.Error.WriteLine("Usage: ContractCheck <MimesisInfection.dll> <Managed> <MelonLoader net35>"); return 2; }
AppDomain.CurrentDomain.AssemblyResolve += (_, wanted) =>
{
    foreach (var folder in new[] { args[2], args[1] })
    {
        var path = Path.GetFullPath(Path.Combine(folder, new AssemblyName(wanted.Name).Name + ".dll"));
        if (File.Exists(path)) return Assembly.LoadFrom(path);
    }
    return null;
};
var mod = Assembly.LoadFrom(Path.GetFullPath(args[0]));
const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
int failures = 0, patches = 0, members = 0;

void Check(string what, Action action)
{
    try { action(); Console.WriteLine($"ok    {what}"); }
    catch (Exception e)
    {
        failures++;
        Console.WriteLine($"FAIL  {what}: {e}");
    }
}

Check("private game members", () => RuntimeHelpers.RunClassConstructor(mod.GetType("Infection.Plugin.GameAccess", true)!.TypeHandle));

var harmony = Assembly.Load("0Harmony");
var instance = Activator.CreateInstance(harmony.GetType("HarmonyLib.Harmony", true)!, "infection.contract")!;
var process = instance.GetType().GetMethod("CreateClassProcessor", new[] { typeof(Type) })!;
foreach (var type in mod.GetTypes().Where(t => t.GetCustomAttributesData().Any(a => a.AttributeType.Name == "HarmonyPatch")))
{
    patches++;
    Check($"patch {type.Name}", () =>
    {
        var processor = process.Invoke(instance, new object[] { type })!;
        var result = (System.Collections.ICollection?)processor.GetType().GetMethod("Patch")!.Invoke(processor, null);
        if (result == null || result.Count == 0) throw new Exception("nothing was patched");
    });
}

// Resolve every member the compiled code uses.
var opcodes = typeof(OpCodes).GetFields().Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => o.Value);
foreach (var type in mod.GetTypes())
foreach (var method in type.GetMembers(All).OfType<MethodBase>())
{
    var il = method.GetMethodBody()?.GetILAsByteArray();
    if (il == null) continue;
    for (int i = 0; i < il.Length;)
    {
        short code = il[i++];
        if (code == 0xFE) code = unchecked((short)(0xFE00 | il[i++]));
        var op = opcodes[code];
        if (op.OperandType is OperandType.InlineMethod or OperandType.InlineField or OperandType.InlineType or OperandType.InlineTok)
        {
            members++;
            int token = BitConverter.ToInt32(il, i);
            try { method.Module.ResolveMember(token, type.IsGenericType ? type.GetGenericArguments() : null, method.IsGenericMethod ? method.GetGenericArguments() : null); }
            catch (Exception e) { failures++; Console.WriteLine($"FAIL  {type.Name}.{method.Name}: {e.Message}"); }
        }
        i += op.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, i),
            _ => 4,
        };
    }
}
Console.WriteLine($"{patches} patches, {members} member uses, {failures} failures");
return failures == 0 ? 0 : 1;
