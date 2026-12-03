namespace XGameToolkitApp
{
    internal static class OvernightPerformancePolicy
    {
        internal static bool Enabled
        {
            get
            {
#if XGAMETOOLKIT_STABILITY_COMPARISON
                return false;
#else
                return true;
#endif
            }
        }
    }
}
