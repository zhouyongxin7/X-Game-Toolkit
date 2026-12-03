namespace XGameToolkitApp
{
    internal interface IHardThreadTransientReads
    {
        bool ReleaseUnowned(string[] retainedIdentities);
    }
}
