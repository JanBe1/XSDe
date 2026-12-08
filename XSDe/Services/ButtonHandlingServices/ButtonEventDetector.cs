using XSDe.Models.Enums;
using XSDe.Models.Records;
using System.Collections.Frozen;
using XSDe.Configuration;
using Microsoft.Extensions.Options;

namespace XSDe.Services.ButtonHandlingServices
{
    public class ButtonEventDetector (TimeProvider timeProvider,
        ILogger<ButtonEventDetector> logger,
        IOptions<InputOptions> inputOptions)
    {

        /// <summary>
        /// The threshold duration for recognizing a long press.
        /// </summary>
        private readonly TimeSpan _longPressThreshold = inputOptions.Value.LongPressThreshold;

        /// <summary>
        /// previous snapshot.
        /// </summary>
        private ControllerSnapshot? _previousSnapshot;

        /// <summary>
        /// Stores the timestamps of button presses to detect long presses and other input patterns.
        /// </summary>
        private Dictionary<XButton, long> _buttonPressTimestamps = new();

        /// <summary>
        /// Compares the snapshot with the previous one and returns the button events it produced.
        /// </summary>
        /// <param name="currentSnapshot">
        ///  The current controller state.
        /// </param>
        public IReadOnlyList<ButtonEvent> Process(ControllerSnapshot currentSnapshot)
        {
            List<ButtonEvent> buttonEvents = new();

            try
            {
                if (_previousSnapshot is null) return buttonEvents;

                if (!currentSnapshot.IsConnected)
                {
                    if (_previousSnapshot.IsConnected)
                    {
                        logger.LogWarning("Controller disconnected");
                        _buttonPressTimestamps.Clear();
                    }
                    return buttonEvents;
                }

                if (!_previousSnapshot.IsConnected)
                {
                    logger.LogInformation("Controller connected");
                }

                var newlyPressed = currentSnapshot.PressedButtons
                    .Except(_previousSnapshot.PressedButtons);

                foreach (var button in newlyPressed)
                {
                    _buttonPressTimestamps[button] = timeProvider.GetTimestamp();
                }

                var newlyReleased = _previousSnapshot.PressedButtons
                   .Except(currentSnapshot.PressedButtons);

                foreach (var button in newlyReleased)
                {
                    if (_buttonPressTimestamps.TryGetValue(button, out var pressTimestamp))
                    {
                        var duration = timeProvider.GetElapsedTime(pressTimestamp);

                        bool isLongPress = duration >= _longPressThreshold;

                        buttonEvents.Add(new ButtonEvent(button, FrozenSet<XButton>.Empty, isLongPress ? PressKind.LongPress : PressKind.ShortPress));

                        _buttonPressTimestamps.Remove(button);
                    }
                }

                return buttonEvents;
            }
            finally
            {
                _previousSnapshot = currentSnapshot;
            }
        }

    }
}
