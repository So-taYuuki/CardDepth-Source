namespace BattleLogic.Core.CardUse.ValueObjects
{
    internal class DepthShiftStep
    {
        public int Value { get; }
        public DepthDirection Direction { get; }

        public DepthShiftStep(
            int value, DepthDirection direction)
        {
            Value = value;
            Direction = direction;
        }
        
    }
    public enum DepthDirection
    {
        Dive,
        Surface
    }
}