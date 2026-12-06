using System.Diagnostics;
using XSDe.Models;
using XSDe.Models.Enums;
using XSDe.Models.Records;
using XSDe.Services.ButtonHandlingServices;
using XSDe.Services.ButtonMappingServices;
using XSDe.Services.Executors;
using XSDe.Services.InputDrivers.Interfaces;

namespace XSDe.Services.BackgroundServices
{
    /// <summary>
    /// Background service that continuously polls the input driver for controller state and processes the input for the deck.
    /// </summary>
    /// <param name="driver">
    /// The input driver to poll for controller state.
    /// </param>
    /// <param name="mappingService">
    /// The service responsible for mapping controller inputs to deck actions.
    /// </param>
    public class XInputDeckService(
        IInputDriver driver, 
        IMappingService mappingService, 
        IActionExecutor actionExecutor,
        ILogger<XInputDeckService> logger,
        ButtonEventDetector buttonEventDetector) : BackgroundService
    {
        /// <summary>
        /// Around 60Hz polling rate for XInput, which is approximately every 16 milliseconds.
        /// </summary>
        private const int PollingIntervalMilliseconds = 16;

        /// <summary>
        /// The maximum number of consecutive poll failures before logging a warning. 
        /// This helps to avoid flooding the logs with warnings if the controller is disconnected or not responding.
        /// </summary>
        private const int MaxConsecutivePollFailuresBeforeWarning = 60;

        /// <summary>
        /// Counts the number of consecutive poll failures to determine when to log a warning about potential controller issues.
        /// </summary>
        private int _consecutivePollFailures;

        /// <summary>
        /// Executes the background service, continuously polling the input driver for controller state and processing the input for the deck.
        /// </summary>
        /// <param name="stoppingToken">The cancellation token to stop the background service.</param>
        /// <returns></returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {

                    // Poll the driver for controller state
                    var buttonEvents = buttonEventDetector.Process(driver.Poll());

                    //for logging purposes
                    _consecutivePollFailures = 0;

                    foreach (var buttonEvent in buttonEvents)
                    {
                        var isLongPress = buttonEvent.PressKind == PressKind.LongPress;

                        var mapping = mappingService.GetMapping(buttonEvent.Button, null, isLongPress);
                        if (mapping is not null)
                        {
                            // Fire and forget non-blocking execution
                            _ = actionExecutor.ExecuteAsync(mapping, stoppingToken);
                        }
                    }

                    // Wait for a short interval before polling again
                }
                catch (Exception ex)
                {
                    _consecutivePollFailures++;
                    if (_consecutivePollFailures == 1 
                        || _consecutivePollFailures % MaxConsecutivePollFailuresBeforeWarning == 0)
                    {
                        logger.LogError(ex,
                            "Error polling controller state. Consecutive failures: {ConsecutivePollFailures}",
                            _consecutivePollFailures
                            );
                    }
                }


                try
                {
                    await Task.Delay(PollingIntervalMilliseconds, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // The task was canceled, exit the loop
                    break;
                }

            }
        }
    }
}
