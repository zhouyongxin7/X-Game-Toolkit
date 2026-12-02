namespace XGameApp
{
    internal enum HardThreadPhase
    {
        ApplyIntent,
        PreviousRecorded,
        Applied,
        RestoreIntent,
        RestorePreviousRecorded,
        Restored,
        Gone,
        Conflict,
        NotApplied
    }
}
