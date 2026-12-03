using System;

namespace XGameToolkitApp
{
    internal sealed class RepairTweak
    {
        public readonly string Key;

        public readonly Func<bool> NeedsRepair;

        public readonly Func<bool> Repair;

        public readonly Func<bool> Restore;

        public readonly Func<string> Describe;

        public readonly Func<bool> RepairedByXGameToolkit;

        public RepairTweak(string key, Func<bool> needsRepair, Func<bool> repair, Func<bool> restore, Func<string> describe, Func<bool> repairedByXGameToolkit)
        {
            Key = key;
            NeedsRepair = needsRepair;
            Repair = repair;
            Restore = restore;
            Describe = describe;
            RepairedByXGameToolkit = repairedByXGameToolkit;
        }
    }
}
