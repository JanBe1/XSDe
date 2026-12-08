using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using XSDe.Configuration;
using XSDe.Models.Enums;
using XSDe.Models.Records;
using XSDe.Services.ButtonHandlingServices;
using XSDe.Tests.Fakes;

namespace XSDe.Tests.TestCases
{
    public class ButtonEventDetectorTests
    {
        private static readonly TimeSpan BelowThreshold = TimeSpan.FromMilliseconds(100);
        private static readonly TimeSpan Threshold = TimeSpan.FromMilliseconds(600);
        private static readonly TimeSpan AboveThreshold = TimeSpan.FromMilliseconds(700);

        private readonly FakeTimeProvider _clock = new();
        private readonly ButtonEventDetector _detector;

        public ButtonEventDetectorTests()
        {
            _detector = new ButtonEventDetector(_clock, NullLogger<ButtonEventDetector>.Instance, Options.Create(new InputOptions { LongPressThreshold = Threshold }));
        }

        [Fact]
        public void FirstSnapshot_ReturnsNoEvents()
        {
            var events = _detector.Process(Connected());

            Assert.Empty(events);
        }

        [Fact]
        public void ButtonHeld_ReturnsNoEventsUntilReleased()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(AboveThreshold);

            var events = _detector.Process(Connected(XButton.A));

            Assert.Empty(events);
        }

        [Fact]
        public void ButtonReleasedBeforeThreshold_EmitsShortPress()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(BelowThreshold);

            var events = _detector.Process(Connected());

            var buttonEvent = Assert.Single(events);
            Assert.Equal(XButton.A, buttonEvent.Button);
            Assert.Equal(PressKind.ShortPress, buttonEvent.PressKind);
        }

        [Fact]
        public void ButtonReleasedAfterThreshold_EmitsLongPress()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(AboveThreshold);

            var events = _detector.Process(Connected());

            var buttonEvent = Assert.Single(events);
            Assert.Equal(XButton.A, buttonEvent.Button);
            Assert.Equal(PressKind.LongPress, buttonEvent.PressKind);
        }

        [Fact]
        public void ButtonReleasedExactlyAtThreshold_EmitsLongPress()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(Threshold);

            var events = _detector.Process(Connected());

            Assert.Equal(PressKind.LongPress, Assert.Single(events).PressKind);
        }

        [Fact]
        public void TwoButtons_ReleasedSeparately_EachMeasuredFromOwnPress()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(TimeSpan.FromMilliseconds(500));
            _detector.Process(Connected(XButton.A, XButton.B));
            _clock.Advance(BelowThreshold);

            var events = _detector.Process(Connected());

            Assert.Equal(2, events.Count);
            Assert.Equal(PressKind.LongPress, events.Single(e => e.Button == XButton.A).PressKind);
            Assert.Equal(PressKind.ShortPress, events.Single(e => e.Button == XButton.B).PressKind);
        }

        [Fact]
        public void ButtonHeldOnFirstSnapshot_ReleaseEmitsNoEvent()
        {
            _detector.Process(Connected(XButton.A));
            _clock.Advance(BelowThreshold);

            var events = _detector.Process(Connected());

            Assert.Empty(events);
        }

        [Fact]
        public void DisconnectWhileHeld_EmitsNoEvent()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));

            var onDisconnect = _detector.Process(Disconnected());
            var onReconnect = _detector.Process(Connected());

            Assert.Empty(onDisconnect);
            Assert.Empty(onReconnect);
        }

        [Fact]
        public void DisconnectedSnapshotStillReportingButtons_ReleaseAfterReconnect_EmitsNoEvent()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _detector.Process(Disconnected(XButton.A));

            var events = _detector.Process(Connected());

            Assert.Empty(events);
        }

        [Fact]
        public void Reconnect_ButtonStillHeld_PressTimeRestartsFromReconnect()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(AboveThreshold);
            _detector.Process(Disconnected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(BelowThreshold);

            var events = _detector.Process(Connected());

            Assert.Equal(PressKind.ShortPress, Assert.Single(events).PressKind);
        }

        // Characterization test of the pre-step-4 behavior: long press is reported on release.
        // Expected to FAIL after step 4 (long press fires once the threshold is reached while held).
        // When that happens, invert it (event while held, nothing on release) instead of deleting it.
        [Fact]
        public void LongPress_IsReportedOnRelease_NotWhileHeld()
        {
            _detector.Process(Connected());
            _detector.Process(Connected(XButton.A));
            _clock.Advance(AboveThreshold);

            var whileHeld = _detector.Process(Connected(XButton.A));
            var onRelease = _detector.Process(Connected());

            Assert.Empty(whileHeld);
            Assert.Equal(PressKind.LongPress, Assert.Single(onRelease).PressKind);
        }

        private static ControllerSnapshot Connected(params XButton[] pressed) => Snapshot(true, pressed);

        private static ControllerSnapshot Disconnected(params XButton[] pressed) => Snapshot(false, pressed);

        private static ControllerSnapshot Snapshot(bool isConnected, XButton[] pressed) =>
            new(isConnected, [.. pressed], 0, 0, 0, 0, 0, 0);
    }
}
