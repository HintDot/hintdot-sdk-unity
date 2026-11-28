using System;
using System.Globalization;
using System.Text;
using HintDotSdk.Core;
using UnityEngine.Networking;

namespace HintDotSdk
{
    /// <summary>
    /// Sends the SDK's batches with <c>UnityWebRequest</c>. <see cref="Post"/> must be called on the
    /// main thread. The answer arrives on the main thread too.
    /// </summary>
    public sealed class UnityTransport : ITransport
    {
        /// <summary>Seconds a request may take before it counts as no answer (status 0).</summary>
        public const int TimeoutSeconds = 30;

        /// <inheritdoc />
        public void Post(string url, string json, Action<HttpResult> done)
        {
            UnityWebRequest request;
            try
            {
                request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
                {
                    uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json))
                    {
                        contentType = "application/json",
                    },
                    downloadHandler = new DownloadHandlerBuffer(),
                    timeout = TimeoutSeconds,
                };
            }
            catch (Exception)
            {
                done(new HttpResult(0));
                return;
            }

            request.SendWebRequest().completed += _ =>
            {
                HttpResult result = ResultOf(request);
                request.Dispose();
                done(result);
            };
        }

        private static HttpResult ResultOf(UnityWebRequest request)
        {
            /* A protocol error still has an answer. Connection and DNS failures have none. */
            if (request.result == UnityWebRequest.Result.ConnectionError || request.responseCode == 0)
            {
                return new HttpResult(0);
            }

            /* The body names the events the server refused (Dispatcher logs them). */
            return new HttpResult((int)request.responseCode, RetryAfter(request.GetResponseHeader("Retry-After")),
                request.downloadHandler?.text);
        }

        private static TimeSpan? RetryAfter(string header)
        {
            if (int.TryParse(header, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seconds) && seconds >= 0)
            {
                return TimeSpan.FromSeconds(seconds);
            }

            return null;
        }
    }
}
