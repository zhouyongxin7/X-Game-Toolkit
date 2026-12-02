namespace XGameApp
{
    internal interface IAppGpuPreferenceLedger
    {
        bool TryRead(out string value);

        bool TryWrite(string value);
    }
}
