using System;

namespace XGameToolkitApp
{
    internal interface IHardThreadGate
    {
        HardThreadTarget Target { get; }

        bool AllowWorkers { get; }

        IDisposable EnterUse();

        void RequireActive();

        void RequireRecovery();
    }
}
