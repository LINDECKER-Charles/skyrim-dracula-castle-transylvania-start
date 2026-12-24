namespace TransylvaniaStart.Patching;

/// <summary>Object-ID range available to the records of an ESL-flagged plugin.</summary>
internal static class EslRange
{
    public const uint Min = 0x800;
    public const uint Max = 0xFFF;

    public static bool Contains(uint objectId) => objectId is >= Min and <= Max;
}
