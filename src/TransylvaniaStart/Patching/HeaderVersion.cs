namespace TransylvaniaStart.Patching;

/// <summary>
/// HEDR version of the patch: always 1.70. The published plugin must load on every runtime from 1.5.97 to 1.6.x; its
/// own records stay in 0x800-0xFFF, the ESL range every runtime reads, so the extended range of 1.71 is not needed.
/// </summary>
internal static class HeaderVersion
{
    public const float Value = 1.70f;
}
