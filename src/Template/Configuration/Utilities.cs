using System.Diagnostics;

namespace fftivc.gameplay.variablecastspeed.Template.Configuration
{
    /// <summary>
    /// General-purpose utility helpers for the configuration system.
    /// </summary>
    public class Utilities
    {
        /// <summary>
        /// Retries a function call until it succeeds or the timeout is reached.
        /// </summary>
        /// <typeparam name="T">The return type of the function.</typeparam>
        /// <param name="getValue">Function that retrieves the value.</param>
        /// <param name="timeout">Maximum time to wait, in milliseconds.</param>
        /// <param name="sleepTime">Time to sleep between retry attempts, in milliseconds.</param>
        /// <param name="token">Optional cancellation token to abort the retry loop early.</param>
        /// <returns>The value returned by <paramref name="getValue"/> on success.</returns>
        /// <exception cref="Exception">Thrown if the timeout is exceeded without a successful call.</exception>
        public static T TryGetValue<T>(Func<T> getValue, int timeout, int sleepTime, CancellationToken token = default) where T : new()
        {
            Stopwatch watch = new Stopwatch();
            watch.Start();
            bool valueSet = false;
            T value = new T();

            while (watch.ElapsedMilliseconds < timeout)
            {
                if (token.IsCancellationRequested)
                    return value;

                try
                {
                    value = getValue();
                    valueSet = true;
                    break;
                }
                catch (Exception) { /* Ignored */ }

                Thread.Sleep(sleepTime);
            }

            if (valueSet == false)
                throw new Exception($"Timeout limit {timeout} exceeded.");

            return value;
        }
    }
}
