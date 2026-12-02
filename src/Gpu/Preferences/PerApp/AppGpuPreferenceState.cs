namespace XGameApp
{
    internal enum AppGpuPreferenceState
    {
        Owned,
        AlreadyLowPower,
        ExternalChange,
        PendingApply,
        PendingRestore,
        CleanupPending
    }
}
