using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace PWEBLAB5.Http;

public class RawHttpClient
{
    private const int MaxRedirects = 10;  // Maximum number of redirects to follow (change this value)
    private const int TimeoutMs = 30000;  // Connection timeout in milliseconds

    public async Task<HttpResponse> SendRequestAsync(string url, bool followRedirects = true)
    {
        var request = HttpRequest.FromUrl(url);
        var response = await SendRequestInternalAsync(request);

        // Handle redirects
        int redirectCount = 0;
        while (followRedirects && response.IsRedirect && redirectCount < MaxRedirects)
        {
            var location = response.Location;
            if (string.IsNullOrEmpty(location))
                break;

            // Handle relative URLs
            if (!location.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !location.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                var baseUrl = request.IsHttps ? "https://" : "http://";
                baseUrl += request.Host;
                if ((request.IsHttps && request.Port != 443) || (!request.IsHttps && request.Port != 80))
                {
                    baseUrl += $":{request.Port}";
                }

                if (location.StartsWith("/"))
                {
                    location = baseUrl + location;
                }
                else
                {
                    location = baseUrl + "/" + location;
                }
            }

            request = HttpRequest.FromUrl(location);
            response = await SendRequestInternalAsync(request);
            redirectCount++;
        }

        return response;
    }

    private async Task<HttpResponse> SendRequestInternalAsync(HttpRequest request)
    {
        using var tcpClient = new TcpClient();

        // Connect with timeout
        var connectTask = tcpClient.ConnectAsync(request.Host, request.Port);
        if (await Task.WhenAny(connectTask, Task.Delay(TimeoutMs)) != connectTask)
        {
            throw new TimeoutException($"Connection to {request.Host}:{request.Port} timed out");
        }

        Stream stream = tcpClient.GetStream();

        // Wrap with SSL if HTTPS
        if (request.IsHttps)
        {
            var sslStream = new SslStream(stream, false, ValidateServerCertificate, null);
            await sslStream.AuthenticateAsClientAsync(request.Host);
            stream = sslStream;
        }

        // Send HTTP request
        var requestBytes = Encoding.ASCII.GetBytes(request.ToHttpString());
        await stream.WriteAsync(requestBytes);
        await stream.FlushAsync();

        // Read HTTP response
        var response = await ReadResponseAsync(stream);

        return response;
    }

    private async Task<HttpResponse> ReadResponseAsync(Stream stream)
    {
        var response = new HttpResponse();
        var reader = new StreamReader(stream, Encoding.UTF8);

        // Read status line
        var statusLine = await reader.ReadLineAsync();
        if (string.IsNullOrEmpty(statusLine))
            throw new Exception("Empty response from server");

        var statusParts = statusLine.Split(' ', 3);
        if (statusParts.Length < 3)
            throw new Exception($"Invalid status line: {statusLine}");

        response.HttpVersion = statusParts[0];
        response.StatusCode = int.Parse(statusParts[1]);
        response.StatusMessage = statusParts[2];

        // Read headers
        string? line;
        while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync()))
        {
            var colonIndex = line.IndexOf(':');
            if (colonIndex > 0)
            {
                var headerName = line[..colonIndex].Trim();
                var headerValue = line[(colonIndex + 1)..].Trim();
                response.Headers[headerName] = headerValue;
            }
        }

        // Read body
        var contentLength = response.GetHeader("Content-Length");
        var transferEncoding = response.GetHeader("Transfer-Encoding");

        if (transferEncoding?.Contains("chunked", StringComparison.OrdinalIgnoreCase) == true)
        {
            // Handle chunked transfer encoding
            response.Body = await ReadChunkedBodyAsync(reader);
        }
        else if (!string.IsNullOrEmpty(contentLength) && int.TryParse(contentLength, out int length))
        {
            // Read specified content length
            var buffer = new char[length];
            int totalRead = 0;
            while (totalRead < length)
            {
                int read = await reader.ReadAsync(buffer, totalRead, length - totalRead);
                if (read == 0) break;
                totalRead += read;
            }
            response.Body = new string(buffer, 0, totalRead);
        }
        else
        {
            // Read until connection closes
            response.Body = await reader.ReadToEndAsync();
        }

        return response;
    }

    private async Task<string> ReadChunkedBodyAsync(StreamReader reader)
    {
        var body = new StringBuilder();

        while (true)
        {
            var chunkSizeLine = await reader.ReadLineAsync();
            if (string.IsNullOrEmpty(chunkSizeLine))
                break;

            // Parse chunk size (hex)
            var chunkSizeParts = chunkSizeLine.Split(';');
            if (!int.TryParse(chunkSizeParts[0], System.Globalization.NumberStyles.HexNumber,
                null, out int chunkSize))
                break;

            if (chunkSize == 0)
            {
                // Last chunk, read trailing headers if any
                await reader.ReadLineAsync();
                break;
            }

            // Read chunk data
            var buffer = new char[chunkSize];
            int totalRead = 0;
            while (totalRead < chunkSize)
            {
                int read = await reader.ReadAsync(buffer, totalRead, chunkSize - totalRead);
                if (read == 0) break;
                totalRead += read;
            }

            body.Append(buffer, 0, totalRead);

            // Read trailing CRLF
            await reader.ReadLineAsync();
        }

        return body.ToString();
    }

    private bool ValidateServerCertificate(
        object sender,
        X509Certificate? certificate,
        X509Chain? chain,
        SslPolicyErrors sslPolicyErrors)
    {
        // For this lab, we'll accept all certificates
        // In production, you should validate properly
        return true;
    }
}