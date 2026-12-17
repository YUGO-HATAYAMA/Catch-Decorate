namespace CatchAndDecorate.Models
{
    public sealed class CreamCoating
    {
        int hundredths;
        public float Percent => hundredths / 100f;
        public bool Frozen => hundredths == 10000;
        float remaining;

        public bool Add(float amount, float seconds)
        {
            if (Frozen || amount <= 0) return false;
            int gain = System.Math.Max(1, (int)System.Math.Round(amount * 100f));
            hundredths = System.Math.Min(10000, hundredths + gain);
            if (Frozen) remaining = seconds;
            return true;
        }

        public bool Tick(float dt)
        {
            if (!Frozen) return false;
            remaining -= dt;
            if (remaining > .0001f) return false;
            hundredths = 5000;
            return true;
        }
    }
}
