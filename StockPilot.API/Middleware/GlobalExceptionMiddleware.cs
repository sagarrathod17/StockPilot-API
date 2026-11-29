using Microsoft.AspNetCore.Mvc;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Domain.Exceptions;
using System.Net;
using System.Text.Json;

namespace StockPilot.API.Middleware;

/// <summary>
/// Centralized exception handling middleware.
/// Maps domain/application exceptions to appropriate HTTP status codes.
/// Never exposes stack traces or sensitive info to the client.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, message, errors) = exception switch
        {
            NotFoundException ex =>
                (HttpStatusCode.NotFound, ex.Message, (List<string>?)[]),

            Application.Common.Exceptions.ValidationException ex =>
                (HttpStatusCode.BadRequest, "Validation failed.",
                 ex.Errors.SelectMany(e => e.Value).ToList()),

            ForbiddenException ex =>
                (HttpStatusCode.Forbidden, ex.Message, (List<string>?)[]),

            UnauthorizedException ex =>
                (HttpStatusCode.Unauthorized, ex.Message, (List<string>?)[]),

            ConflictException ex =>
                (HttpStatusCode.Conflict, ex.Message, (List<string>?)[]),

            InsufficientStockException ex =>
                (HttpStatusCode.BadRequest, ex.Message, (List<string>?)[]),

            DuplicateOperationException ex =>
                (HttpStatusCode.Conflict, ex.Message, (List<string>?)[]),

            BusinessRuleViolationException ex =>
                (HttpStatusCode.UnprocessableEntity, ex.Message, (List<string>?)[]),

            DomainException ex =>
                (HttpStatusCode.BadRequest, ex.Message, (List<string>?)[]),

            UnauthorizedAccessException =>
                (HttpStatusCode.Unauthorized, "Authentication is required.", (List<string>?)[]),

            Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException =>
                (HttpStatusCode.Conflict,
                 "The record was modified by another user. Please refresh and try again.", (List<string>?)[]),

            _ => (HttpStatusCode.InternalServerError,
                  "An unexpected error occurred. Please try again later.", (List<string>?)[])
        };

        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            success = false,
            message,
            errors = errors ?? [],
            traceId = context.TraceIdentifier
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
