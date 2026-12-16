using CatchAndDecorate.Views;

namespace CatchAndDecorate
{
    internal static class GorillaTactics
    {
        // Distances are measured from the model pivot, with the fists 3–6 m in front.
        public static GorillaAttack Choose(float distance, GorillaAttack? last)
        {
            if (distance > 7) return GorillaAttack.LeapSlam;
            if (distance > 5)
                return last == GorillaAttack.StepPunch ? GorillaAttack.LeapSlam : GorillaAttack.StepPunch;
            return last == GorillaAttack.LowSweep ? GorillaAttack.StepPunch : GorillaAttack.LowSweep;
        }
    }
}
