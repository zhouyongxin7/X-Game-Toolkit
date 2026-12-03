namespace XGameToolkitApp
{
    internal enum HardThreadFailureKind
    {
        None,
        ObservationUnavailable,
        AuthorityUnavailable,
        InvalidRequest,
        WriteOrDurabilityFault,
        RecoveryPending
    }
}
