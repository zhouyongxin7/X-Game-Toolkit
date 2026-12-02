namespace XGameApp
{
    internal interface IPrivacyRecoveryBackend
    {
        bool Restore(PerformanceActionStore.Receipt receipt);
    }
}
