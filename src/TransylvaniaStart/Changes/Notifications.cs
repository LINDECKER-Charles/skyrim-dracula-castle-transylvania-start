using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>Short texts in the corner of the screen, shown by the scripts.</summary>
internal static class Notifications
{
    public static void Add(PatchContext context, FormKey key, string editorId, string text) =>
        context.Patch.Messages.Add(new Message(key, SkyrimRelease.SkyrimSE)
        {
            EditorID = editorId,
            Description = text,
            DisplayTime = 3,
            INAM = new byte[4],
        });
}
