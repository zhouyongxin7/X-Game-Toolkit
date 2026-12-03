namespace XGameToolkitApp
{
    internal interface IPrivacyRecoveryBackend
    {
        bool Restore(PerformanceActionStore.Receipt receipt);
    }
}
