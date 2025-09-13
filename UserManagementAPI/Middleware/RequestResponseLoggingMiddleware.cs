using System.Diagnostics;
using System.Text;

namespace UserManagementAPI.Middleware
{
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

        public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var stopwatch = Stopwatch.StartNew();
            var requestId = Guid.NewGuid().ToString("N")[..8];
            
            // Log incoming request
            await LogRequestAsync(context, requestId);

            // Capture original response body stream
            var originalResponseBodyStream = context.Response.Body;
            
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            try
            {
                // Continue to next middleware
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();
                
                // Log outgoing response
                await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds);
                
                // Copy response back to original stream
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                await responseBodyStream.CopyToAsync(originalResponseBodyStream);
            }
        }

        private async Task LogRequestAsync(HttpContext context, string requestId)
        {
            try
            {
                var request = context.Request;
                var requestInfo = new
                {
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow,
                    Method = request.Method,
                    Path = request.Path.Value,
                    QueryString = request.QueryString.Value,
                    Headers = GetSafeHeaders(request.Headers),
                    UserAgent = request.Headers.UserAgent.ToString(),
                    RemoteIpAddress = context.Connection.RemoteIpAddress?.ToString(),
                    ContentType = request.ContentType,
                    ContentLength = request.ContentLength
                };

                // Log request body for POST/PUT requests (excluding sensitive data)
                string requestBody = "";
                if (request.Method == "POST" || request.Method == "PUT")
                {
                    requestBody = await ReadRequestBodyAsync(request);
                }

                _logger.LogInformation(
                    "Incoming Request [{RequestId}]: {Method} {Path}{QueryString} | " +
                    "UserAgent: {UserAgent} | RemoteIP: {RemoteIP} | ContentType: {ContentType} | " +
                    "ContentLength: {ContentLength} | Body: {RequestBody}",
                    requestInfo.RequestId,
                    requestInfo.Method,
                    requestInfo.Path,
                    requestInfo.QueryString,
                    requestInfo.UserAgent,
                    requestInfo.RemoteIpAddress,
                    requestInfo.ContentType,
                    requestInfo.ContentLength,
                    SanitizeRequestBody(requestBody)
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging request information for RequestId: {RequestId}", requestId);
            }
        }

        private async Task LogResponseAsync(HttpContext context, string requestId, long elapsedMilliseconds)
        {
            try
            {
                var response = context.Response;
                var responseInfo = new
                {
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow,
                    StatusCode = response.StatusCode,
                    ContentType = response.ContentType,
                    ContentLength = response.ContentLength,
                    ElapsedMilliseconds = elapsedMilliseconds
                };

                // Read response body
                string responseBody = "";
                if (response.Body.CanSeek)
                {
                    response.Body.Seek(0, SeekOrigin.Begin);
                    responseBody = await new StreamReader(response.Body).ReadToEndAsync();
                    response.Body.Seek(0, SeekOrigin.Begin);
                }

                var logLevel = GetLogLevelFromStatusCode(response.StatusCode);
                
                _logger.Log(logLevel,
                    "Outgoing Response [{RequestId}]: {StatusCode} | ContentType: {ContentType} | " +
                    "ContentLength: {ContentLength} | Duration: {ElapsedMilliseconds}ms | Body: {ResponseBody}",
                    responseInfo.RequestId,
                    responseInfo.StatusCode,
                    responseInfo.ContentType,
                    responseInfo.ContentLength,
                    responseInfo.ElapsedMilliseconds,
                    SanitizeResponseBody(responseBody, response.StatusCode)
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging response information for RequestId: {RequestId}", requestId);
            }
        }

        private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
        {
            try
            {
                request.EnableBuffering();
                request.Body.Position = 0;
                
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync();
                request.Body.Position = 0;
                
                return body;
            }
            catch
            {
                return "[Unable to read request body]";
            }
        }

        private static Dictionary<string, string> GetSafeHeaders(IHeaderDictionary headers)
        {
            var safeHeaders = new Dictionary<string, string>();
            var sensitiveHeaders = new[] { "authorization", "x-api-key", "cookie", "set-cookie" };

            foreach (var header in headers)
            {
                var key = header.Key.ToLowerInvariant();
                if (sensitiveHeaders.Contains(key))
                {
                    safeHeaders[header.Key] = "[REDACTED]";
                }
                else
                {
                    safeHeaders[header.Key] = string.Join(", ", header.Value.ToArray());
                }
            }

            return safeHeaders;
        }

        private static string SanitizeRequestBody(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
                return "[Empty]";

            // Limit body length for logging
            if (body.Length > 1000)
                body = body[..1000] + "...[Truncated]";

            // Remove sensitive data patterns (basic implementation)
            if (body.Contains("password", StringComparison.OrdinalIgnoreCase) ||
                body.Contains("token", StringComparison.OrdinalIgnoreCase))
            {
                return "[Contains sensitive data - REDACTED]";
            }

            return body;
        }

        private static string SanitizeResponseBody(string body, int statusCode)
        {
            if (string.IsNullOrWhiteSpace(body))
                return "[Empty]";

            // Limit body length for logging
            if (body.Length > 500)
                body = body[..500] + "...[Truncated]";

            // Don't log full error responses for security
            if (statusCode >= 400)
                return "[Error response - content redacted for security]";

            return body;
        }

        private static LogLevel GetLogLevelFromStatusCode(int statusCode)
        {
            return statusCode switch
            {
                >= 500 => LogLevel.Error,
                >= 400 => LogLevel.Warning,
                >= 300 => LogLevel.Information,
                _ => LogLevel.Information
            };
        }
    }
}