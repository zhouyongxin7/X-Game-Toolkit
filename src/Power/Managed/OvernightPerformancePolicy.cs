namespace XGameApp
{
    internal static class OvernightPerformancePolicy
    {
        internal static bool Enabled
        {
            get
            {
#if XGAME_STABILITY_COMPARISON
                return false;
#else
                return true;
#endif
            }
        }
    }
}
