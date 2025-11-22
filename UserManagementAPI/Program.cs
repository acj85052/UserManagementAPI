using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Error-handling middleware
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var logger = app.Logger;
        logger.LogError(ex, "Unhandled exception: {method} {path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred." });
    }
});

// Authentication middleware
app.Use(async (context, next) =>
{
    if (!context.Request.Headers.TryGetValue("Authorization", out var token))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsync("Unauthorized: Missing token");
        return;
    }

    var validToken = "my-secret-token"; // replace with real validation
    if (!string.Equals(token, validToken, StringComparison.Ordinal))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsync("Unauthorized: Invalid token");
        return;
    }

    await next();
});

// Logging middleware
app.Use(async (context, next) =>
{
    var logger = app.Logger;
    logger.LogInformation("Incoming Request: {method} {path}", context.Request.Method, context.Request.Path);

    await next();

    logger.LogInformation("Outgoing Response: {statusCode}", context.Response.StatusCode);
});

// In-memory list of users
var users = new List<User>
{
    new User("Alice", 25),
    new User("Bob", 30)
};

// Endpoints
app.MapGet("/users", () => users);

app.MapGet("/users/{username}", (string username) =>
{
    var user = users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    return user is not null ? Results.Ok(user) : Results.NotFound();
});

app.MapPost("/users", (User newUser) =>
{
    users.Add(newUser);
    return Results.Created($"/users/{newUser.Username}", newUser);
});

app.MapPut("/users/{username}", (string username, User updatedUser) =>
{
    var user = users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    if (user is null) return Results.NotFound();

    users.Remove(user);
    users.Add(updatedUser);
    return Results.Ok(updatedUser);
});

app.MapDelete("/users/{username}", (string username) =>
{
    var user = users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    if (user is null) return Results.NotFound();

    users.Remove(user);
    return Results.NoContent();
});

app.Run();

// public record User(string Username, int Userage);
