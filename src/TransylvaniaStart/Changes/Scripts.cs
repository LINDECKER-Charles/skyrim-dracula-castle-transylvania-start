using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>Builds script attachments. Every property is an object property.</summary>
internal static class Scripts
{
    public static ScriptEntry Entry(string name, params (string Property, FormKey Value)[] properties)
    {
        var entry = new ScriptEntry { Name = name, Flags = ScriptEntry.Flag.Local };
        entry.Properties.AddRange(properties.Select(p => new ScriptObjectProperty
        {
            Name = p.Property,
            Flags = ScriptProperty.Flag.Edited,
            Object = p.Value.ToLink<ISkyrimMajorRecordGetter>(),
        }));
        return entry;
    }

    public static VirtualMachineAdapter Attach(ScriptEntry entry)
    {
        var adapter = new VirtualMachineAdapter();
        adapter.Scripts.Add(entry);
        return adapter;
    }
}
