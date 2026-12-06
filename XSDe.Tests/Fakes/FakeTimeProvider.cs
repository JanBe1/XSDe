namespace XSDe.Tests.Fakes
{
    /// <summary>
    /// Manually advanced clock for deterministic time-based tests.
    /// </summary>
    public sealed class FakeTimeProvider : TimeProvider
    {
        private long _timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan duration) => _timestamp += duration.Ticks;
    }
}
