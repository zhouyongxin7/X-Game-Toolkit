namespace XGameApp
{
    internal interface IBusyInteractive
    {
        bool Busy { get; set; }

        bool CanInteract { get; }
    }
}
