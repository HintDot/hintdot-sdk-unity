using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace HintDotSdk.Tests
{
    /// <summary>
    /// A one-request HTTP server on a free loopback port: reads the request, keeps its body and
    /// answers with a fixed status and headers. A raw socket, so it needs no URL reservation.
    /// </summary>
    public sealed class CannedHttpServer : IDisposable
    {
        private readonly TcpListener listener;
        private readonly Thread thread;

        /// <param name="status">the status line after <c>HTTP/1.1</c>, e.g. <c>202 Accepted</c></param>
        /// <param name="headers">extra header lines, e.g. <c>Retry-After: 7</c>. May be empty</param>
        public CannedHttpServer(string status, params string[] headers)
        {
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Url = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/v1/events";
            thread = new Thread(() => Serve(status, headers)) { IsBackground = true };
            thread.Start();
        }

        /// <summary>Where to send the request.</summary>
        public string Url { get; }

        /// <summary>The body of the request received, or <c>null</c> before it arrives.</summary>
        public volatile string Body;

        /// <inheritdoc />
        public void Dispose()
        {
            listener.Stop();
        }

        private void Serve(string status, string[] headers)
        {
            try
            {
                using (TcpClient client = listener.AcceptTcpClient())
                using (NetworkStream stream = client.GetStream())
                {
                    Body = ReadBody(stream);
                    var answer = new StringBuilder("HTTP/1.1 " + status + "\r\n");
                    foreach (string header in headers)
                    {
                        answer.Append(header).Append("\r\n");
                    }

                    answer.Append("Content-Length: 0\r\nConnection: close\r\n\r\n");
                    byte[] bytes = Encoding.ASCII.GetBytes(answer.ToString());
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
            catch (SocketException)
            {
                /* Stopped before a request came. */
            }
            catch (InvalidOperationException)
            {
                /* Stopped before a request came, or before this thread began to wait for one. */
            }
        }

        private static string ReadBody(NetworkStream stream)
        {
            var received = new StringBuilder();
            var buffer = new byte[8192];
            int headerEnd = -1;
            int length = 0;
            while (true)
            {
                int read = stream.Read(buffer, 0, buffer.Length);
                if (read <= 0)
                {
                    break;
                }

                received.Append(Encoding.UTF8.GetString(buffer, 0, read));
                string text = received.ToString();
                if (headerEnd < 0)
                {
                    headerEnd = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                    if (headerEnd >= 0)
                    {
                        length = ContentLength(text.Substring(0, headerEnd));
                    }
                }

                if (headerEnd >= 0 && Encoding.UTF8.GetByteCount(text.Substring(headerEnd + 4)) >= length)
                {
                    return text.Substring(headerEnd + 4);
                }
            }

            return headerEnd >= 0 ? received.ToString().Substring(headerEnd + 4) : string.Empty;
        }

        private static int ContentLength(string head)
        {
            foreach (string line in head.Split(new[] { "\r\n" }, StringSplitOptions.None))
            {
                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(line.Substring("Content-Length:".Length).Trim(), out int value))
                {
                    return value;
                }
            }

            return 0;
        }
    }
}
