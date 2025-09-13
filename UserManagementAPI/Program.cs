using UserManagementAPI.Services;
using UserManagementAPI.Models;
using UserManagementAPI.DTOs;
using UserManagementAPI.Middleware;
using UserManagementAPI.Helpers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Add validation services
builder.Services.Configure<RouteOptions>(options =>
{
    options.LowercaseUrls = true;
});

// Configure authentication options
builder.Services.AddSingleton(new TokenAuthenticationOptions
{
    ExcludedPaths = new List<string>
    {
        "/",                    // Welcome endpoint
        "/openapi",            // OpenAPI documentation
        "/swagger",            // Swagger UI (if used)
        "/health",             // Health check endpoint
        "/api/auth"            // Authentication endpoints (if you add them later)
    }
});

builder.Services.AddSingleton<IUserService, UserService>();

var app = builder.Build();

// Configure the HTTP request pipeline in the correct order:
// 1. Error-handling middleware first (catches all exceptions)
app.UseMiddleware<GlobalExceptionMiddleware>();

// 2. Authentication middleware next (validates tokens)
app.UseMiddleware<TokenAuthenticationMiddleware>();

// 3. Logging middleware last (logs after authentication)
app.UseMiddleware<RequestResponseLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Only use HTTPS redirection in production or when HTTPS is properly configured
if (app.Environment.IsProduction())
{
    app.UseHttpsRedirection();
}

// Health check endpoint (no authentication required)
app.MapGet("/health", () => 
{
    return Results.Ok(new { 
        status = "healthy",
        timestamp = DateTime.UtcNow,
        version = "1.0.0"
    });
})
.WithName("HealthCheck")
.WithOpenApi();

// Root endpoint - Welcome message (no authentication required)
app.MapGet("/", () => 
{
    return Results.Ok(new { 
        message = "Welcome to User Management API", 
        version = "1.0.0",
        timestamp = DateTime.UtcNow,
        authentication = new
        {
            required = true,
            tokenTypes = new[] { "Bearer token", "X-API-Token header", "token query parameter" },
            demoTokens = new
            {
                admin = "demo-admin-token-123",
                user = "demo-user-token-456",
                readOnly = "demo-readonly-token-789"
            }
        },
        endpoints = new
        {
            health = "GET /health",
            getAllUsers = "GET /api/users",
            getUserById = "GET /api/users/{id}",
            createUser = "POST /api/users",
            updateUser = "PUT /api/users/{id}",
            deleteUser = "DELETE /api/users/{id}",
            apiDocumentation = "/openapi/v1.json"
        }
    });
})
.WithName("Welcome")
.WithOpenApi();

// User Management CRUD Endpoints

// GET: Retrieve all users
app.MapGet("/api/users", async (IUserService userService) =>
{
    var users = await userService.GetAllUsersAsync();
    return Results.Ok(users);
})
.WithName("GetAllUsers")
.WithOpenApi();

// GET: Retrieve a specific user by ID
app.MapGet("/api/users/{id:int}", async (int id, IUserService userService) =>
{
    if (id <= 0)
    {
        return Results.BadRequest(new { 
            message = "Invalid user ID", 
            timestamp = DateTime.UtcNow 
        });
    }

    var user = await userService.GetUserByIdAsync(id);
    return user is not null ? Results.Ok(user) : Results.NotFound(new { 
        message = $"User with ID {id} not found.",
        timestamp = DateTime.UtcNow 
    });
})
.WithName("GetUserById")
.WithOpenApi();

// POST: Add a new user
app.MapPost("/api/users", async (CreateUserDto createUserDto, IUserService userService) =>
{
    // Validate input
    var (isValid, errors) = ValidationHelper.ValidateModel(createUserDto);
    if (!isValid)
    {
        return Results.BadRequest(new { 
            message = "Validation failed", 
            errors = errors,
            timestamp = DateTime.UtcNow 
        });
    }

    var user = new User
    {
        FirstName = createUserDto.FirstName.Trim(),
        LastName = createUserDto.LastName.Trim(),
        Email = createUserDto.Email.Trim().ToLowerInvariant()
    };

    var createdUser = await userService.CreateUserAsync(user);
    return Results.Created($"/api/users/{createdUser.Id}", createdUser);
})
.WithName("CreateUser")
.WithOpenApi();

// PUT: Update an existing user's details
app.MapPut("/api/users/{id:int}", async (int id, UpdateUserDto updateUserDto, IUserService userService) =>
{
    // Validate ID
    if (id <= 0)
    {
        return Results.BadRequest(new { 
            message = "Invalid user ID", 
            timestamp = DateTime.UtcNow 
        });
    }

    // Validate input
    var (isValid, errors) = ValidationHelper.ValidateModel(updateUserDto);
    if (!isValid)
    {
        return Results.BadRequest(new { 
            message = "Validation failed", 
            errors = errors,
            timestamp = DateTime.UtcNow 
        });
    }

    var user = new User
    {
        FirstName = updateUserDto.FirstName.Trim(),
        LastName = updateUserDto.LastName.Trim(),
        Email = updateUserDto.Email.Trim().ToLowerInvariant()
    };

    var updatedUser = await userService.UpdateUserAsync(id, user);
    return updatedUser is not null ? Results.Ok(updatedUser) : Results.NotFound(new { 
        message = $"User with ID {id} not found.",
        timestamp = DateTime.UtcNow 
    });
})
.WithName("UpdateUser")
.WithOpenApi();

// DELETE: Remove a user by ID
app.MapDelete("/api/users/{id:int}", async (int id, IUserService userService) =>
{
    if (id <= 0)
    {
        return Results.BadRequest(new { 
            message = "Invalid user ID", 
            timestamp = DateTime.UtcNow 
        });
    }

    var deleted = await userService.DeleteUserAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound(new { 
        message = $"User with ID {id} not found.",
        timestamp = DateTime.UtcNow 
    });
})
.WithName("DeleteUser")
.WithOpenApi();

app.Run();
