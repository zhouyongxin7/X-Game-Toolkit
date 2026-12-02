using System;

namespace XGameApp
{
    internal struct ManualMemoryCombineInformation
    {
        internal IntPtr EventHandle;

        internal UIntPtr PagesCombined;

        internal uint Flags;
    }
}
