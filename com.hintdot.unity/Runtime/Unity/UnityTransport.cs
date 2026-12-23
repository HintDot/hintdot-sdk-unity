using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HintDotSdk.Core;
using UnityEngine.Networking;

namespace HintDotSdk
{
    /// <summary>
    /// Sends the SDK's batches and the files of feedback messages with <c>UnityWebRequest</c>. Its calls must be made
    /// on the main thread. The answer arrives on the main thread too.
    /// </summary>
    public sealed class UnityTransport : ITransport
    {
        /// <summary>Seconds a request may take before it counts as no answer (status 0).</summary>
        public const int TimeoutSeconds = 30;

        /// <summary>
        /// Seconds a file from disk may take: a 50 MB save over a slow link needs minutes, as the server's own limit of
        /// 300 seconds allows.
        /// </summary>
        public const int FileTimeoutSeconds = 300;

        /// <inheritdoc />
        public void Post(string url, string json, Action<HttpResult> done)
        {
            Send(url, Encoding.UTF8.GetBytes(json), "application/json", null, done);
        }

        /// <inheritdoc />
        /// <remarks>
        /// Must be called on the main thread. The answer arrives on the main thread too. A file goes through
        /// <c>UploadHandlerFile</c>, read from disk as it is sent, so a 50 MB save never sits in managed memory.
        /// </remarks>
        public void PostFile(string url, string apiKey, string contentType, IDictionary<string, string> headers,
            byte[] body, string path, Action<HttpResult> done)
        {
            Send(url, body, path, contentType, apiKey, headers, done);
        }

        private static void Send(string url, byte[] body, string contentType, string apiKey, Action<HttpResult> done)
        {
            Send(url, body, null, contentType, apiKey, null, done);
        }

        private static void Send(string url, byte[] body, string path, string contentType, string apiKey,
            IDictionary<string, string> headers, Action<HttpResult> done)
        {
            UnityWebRequest request;
            try
            {
                UploadHandler upload = body != null ? new UploadHandlerRaw(body) : (UploadHandler)new UploadHandlerFile(path);
                upload.contentType = contentType;
                request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
                {
                    uploadHandler = upload,
                    downloadHandler = new DownloadHandlerBuffer(),
                    timeout = body != null ? TimeoutSeconds : FileTimeoutSeconds,
                };
                if (apiKey != null)
                {
                    request.SetRequestHeader("X-Api-Key", apiKey);
                }

                if (headers != null)
                {
                    foreach (KeyValuePair<string, string> header in headers)
                    {
                        request.SetRequestHeader(header.Key, header.Value);
                    }
                }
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
