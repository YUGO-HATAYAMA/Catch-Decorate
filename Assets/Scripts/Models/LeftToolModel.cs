namespace CatchAndDecorate.Models
{
    public enum LeftTool { Tongs, PipingBag }

    public sealed class LeftToolModel
    {
        public LeftTool Current { get; private set; } = LeftTool.Tongs;

        public void Toggle()
        {
            Current = Current == LeftTool.Tongs ? LeftTool.PipingBag : LeftTool.Tongs;
        }
    }
}
