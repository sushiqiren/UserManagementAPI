using System.Net;
using System.Text.Json;

namespace UserManagementAPI.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IWebHostEnvironment _environment;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IWebHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                var requestId = context.TraceIdentifier;
                _logger.LogError(ex, 
                    "Unhandled exception occurred. RequestId: {RequestId}, Path: {Path}, Method: {Method}, User: {User}",
                    requestId, 
                    context.Request.Path, 
                    context.Request.Method,
                    context.User?.Identity?.Name ?? "Anonymous");
                
                await HandleExceptionAsync(context, ex, requestId);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception, string requestId)
        {
            context.Response.ContentType = "application/json";
            
            var (statusCode, error) = GetErrorResponse(exception, requestId);
            context.Response.StatusCode = (int)statusCode;

            var jsonResponse = JsonSerializer.Serialize(error, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = _environment.IsDevelopment()
            });

            await context.Response.WriteAsync(jsonResponse);
        }

        private (HttpStatusCode statusCode, object error) GetErrorResponse(Exception exception, string requestId)
        {
            var timestamp = DateTime.UtcNow;
            var isDevelopment = _environment.IsDevelopment();

            return exception switch
            {
                ArgumentException or ArgumentNullException => (
                    HttpStatusCode.BadRequest,
                    new
                    {
                        error = new
                        {
                            type = "ValidationError",
                            message = "Invalid request data provided.",
                            details = exception.Message,
                            requestId = requestId,
                            timestamp = timestamp,
                            stackTrace = isDevelopment ? exception.StackTrace : null
                        }
                    }
                ),
                
                InvalidOperationException => (
                    HttpStatusCode.BadRequest,
                    new
                    {
                        error = new
                        {
                            type = "BusinessLogicError",
                            message = "The requested operation cannot be completed.",
                            details = exception.Message,
                            requestId = requestId,
                            timestamp = timestamp,
                            stackTrace = isDevelopment ? exception.StackTrace : null
                        }
                    }
                ),
                
                KeyNotFoundException => (
                    HttpStatusCode.NotFound,
                    new
                    {
                        error = new
                        {
                            type = "ResourceNotFound",
                            message = "The requested resource was not found.",
                            details = exception.Message,
                            requestId = requestId,
                            timestamp = timestamp
                        }
                    }
                ),
                
                UnauthorizedAccessException => (
                    HttpStatusCode.Unauthorized,
                    new
                    {
                        error = new
                        {
                            type = "AuthenticationError",
                            message = "Authentication is required to access this resource.",
                            details = "Please provide a valid authentication token.",
                            requestId = requestId,
                            timestamp = timestamp
                        }
                    }
                ),
                
                TimeoutException => (
                    HttpStatusCode.RequestTimeout,
                    new
                    {
                        error = new
                        {
                            type = "TimeoutError",
                            message = "The request timed out.",
                            details = "Please try again later.",
                            requestId = requestId,
                            timestamp = timestamp
                        }
                    }
                ),
                
                _ => (
                    HttpStatusCode.InternalServerError,
                    new
                    {
                        error = new
                        {
                            type = "InternalServerError",
                            message = "An unexpected error occurred while processing your request.",
                            details = isDevelopment ? exception.Message : "Please contact support if the problem persists.",
                            requestId = requestId,
                            timestamp = timestamp,
                            stackTrace = isDevelopment ? exception.StackTrace : null
                        }
                    }
                )
            };
        }
    }
}