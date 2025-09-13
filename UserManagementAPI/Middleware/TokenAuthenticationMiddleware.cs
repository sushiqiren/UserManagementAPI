using System.Text;
using System.Security.Claims;
using System.Text.Json;

namespace UserManagementAPI.Middleware
{
    public class TokenAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TokenAuthenticationMiddleware> _logger;
        private readonly TokenAuthenticationOptions _options;

        public TokenAuthenticationMiddleware(
            RequestDelegate next, 
            ILogger<TokenAuthenticationMiddleware> logger,
            TokenAuthenticationOptions options)
        {
            _next = next;
            _logger = logger;
            _options = options;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                // Skip authentication for excluded paths
                if (IsExcludedPath(context.Request.Path))
                {
                    await _next(context);
                    return;
                }

                var token = ExtractToken(context.Request);
                
                if (string.IsNullOrEmpty(token))
                {
                    _logger.LogWarning("Authentication failed: No token provided for {Path}", context.Request.Path);
                    await WriteUnauthorizedResponse(context, "Authentication token is required.");
                    return;
                }

                var validationResult = ValidateToken(token);
                
                if (!validationResult.IsValid)
                {
                    _logger.LogWarning("Authentication failed: Invalid token for {Path}. Reason: {Reason}", 
                        context.Request.Path, validationResult.ErrorMessage);
                    await WriteUnauthorizedResponse(context, validationResult.ErrorMessage);
                    return;
                }

                // Set user context
                if (validationResult.Principal != null)
                {
                    context.User = validationResult.Principal;
                }
                
                _logger.LogDebug("Authentication successful for user {UserId} accessing {Path}", 
                    validationResult.UserId, context.Request.Path);

                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in authentication middleware");
                await WriteUnauthorizedResponse(context, "Authentication service error.");
            }
        }

        private bool IsExcludedPath(PathString path)
        {
            return _options.ExcludedPaths.Any(excludedPath => 
                path.StartsWithSegments(excludedPath, StringComparison.OrdinalIgnoreCase));
        }

        private static string? ExtractToken(HttpRequest request)
        {
            // Check Authorization header first (Bearer token)
            var authHeader = request.Headers.Authorization.FirstOrDefault();
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return authHeader[7..]; // Remove "Bearer " prefix
            }

            // Check for custom header
            var customToken = request.Headers["X-API-Token"].FirstOrDefault();
            if (!string.IsNullOrEmpty(customToken))
            {
                return customToken;
            }

            // Check query parameter as fallback
            var queryToken = request.Query["token"].FirstOrDefault();
            if (!string.IsNullOrEmpty(queryToken))
            {
                return queryToken;
            }

            return null;
        }

        private TokenValidationResult ValidateToken(string token)
        {
            try
            {
                // For demo purposes, we'll use a simple token validation
                // In production, you would validate JWT tokens or call an auth service
                
                // Check if it's one of our valid demo tokens
                var validTokens = new Dictionary<string, TokenInfo>
                {
                    ["demo-admin-token-123"] = new("admin", "Administrator", new[] { "admin", "user" }),
                    ["demo-user-token-456"] = new("user1", "Regular User", new[] { "user" }),
                    ["demo-readonly-token-789"] = new("readonly", "Read Only User", new[] { "readonly" })
                };

                if (validTokens.TryGetValue(token, out var tokenInfo))
                {
                    var claims = new List<Claim>
                    {
                        new(ClaimTypes.NameIdentifier, tokenInfo.UserId),
                        new(ClaimTypes.Name, tokenInfo.UserName),
                        new("token_type", "demo")
                    };

                    // Add role claims
                    claims.AddRange(tokenInfo.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

                    var identity = new ClaimsIdentity(claims, "Token");
                    var principal = new ClaimsPrincipal(identity);

                    return new TokenValidationResult
                    {
                        IsValid = true,
                        Principal = principal,
                        UserId = tokenInfo.UserId,
                        UserName = tokenInfo.UserName
                    };
                }

                // For more realistic validation, check token format and expiration
                if (IsValidTokenFormat(token))
                {
                    // This would normally validate against a JWT library or auth service
                    // For demo, we'll simulate expired or invalid tokens
                    if (token.Contains("expired"))
                    {
                        return new TokenValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = "Token has expired."
                        };
                    }
                    
                    if (token.Contains("invalid"))
                    {
                        return new TokenValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = "Token signature is invalid."
                        };
                    }
                }

                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid token format or unauthorized token."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating token");
                return new TokenValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Token validation error."
                };
            }
        }

        private static bool IsValidTokenFormat(string token)
        {
            // Basic token format validation
            return !string.IsNullOrWhiteSpace(token) && 
                   token.Length >= 10 && 
                   token.Length <= 500 &&
                   !token.Contains(' ');
        }

        private static async Task WriteUnauthorizedResponse(HttpContext context, string message)
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";
            
            var response = new
            {
                error = new
                {
                    type = "AuthenticationError",
                    message = "Authentication failed.",
                    details = message,
                    timestamp = DateTime.UtcNow,
                    requestId = context.TraceIdentifier
                }
            };

            var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(jsonResponse);
        }
    }

    // Configuration options for the authentication middleware
    public class TokenAuthenticationOptions
    {
        public List<string> ExcludedPaths { get; set; } = new();
        public string TokenValidationEndpoint { get; set; } = "";
        public TimeSpan TokenValidationTimeout { get; set; } = TimeSpan.FromSeconds(30);
    }

    // Token validation result
    public class TokenValidationResult
    {
        public bool IsValid { get; set; }
        public ClaimsPrincipal? Principal { get; set; }
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string ErrorMessage { get; set; } = "";
    }

    // Token information for demo purposes
    public record TokenInfo(string UserId, string UserName, string[] Roles);
}