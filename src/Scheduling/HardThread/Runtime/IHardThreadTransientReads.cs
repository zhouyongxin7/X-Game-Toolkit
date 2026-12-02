namespace XGameApp
{
    internal interface IHardThreadTransientReads
    {
        bool ReleaseUnowned(string[] retainedIdentities);
    }
}
