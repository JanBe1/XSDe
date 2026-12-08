namespace XSDe.Configuration
{
    /// <summary>
    /// Input handling settings, bound from the <see cref="SectionName"/> configuration section.
    /// </summary>
    public class InputOptions
    {
        public const string SectionName = "Input";

        /// <summary>
        /// Hold duration at or above which a press is reported as a long press.
        /// Configured as a TimeSpan string, e.g. "00:00:00.600" (a bare "600" parses as 600 days).
        /// </summary>
        public TimeSpan LongPressThreshold { get; init; } = TimeSpan.FromMilliseconds(600);
    }
}
