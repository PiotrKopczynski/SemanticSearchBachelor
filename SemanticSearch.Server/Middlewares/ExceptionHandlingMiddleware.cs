using Gremlin.Net.Driver.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;
using SemanticSearch.Server.CustomExceptions;
using System.ComponentModel.DataAnnotations;
using System.Threading;

namespace SemanticSearch.Server.ExceptionHandlers
{
    public class ExceptionHandlingMiddleware 
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next,
            ILogger<ExceptionHandlingMiddleware> logger)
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
            catch (Exception e)
            {
                await HandleExceptionAsync(context, e);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            _logger.LogError(
            exception, "Exception caught in the GlobalExceptionHandlerMiddleware: {Message}", exception.Message);
            ProblemDetails result;
            context.Response.ContentType = "application/json";
            switch (exception)
            {
                case ValidationException:
                    result = new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Type = exception.GetType().Name,
                        Title = exception.Message, // We provide a fitting message in this exception
                    };
                    break;
                case GremlinQueryExecutionException:
                case ResponseException:
                    result = new ProblemDetails
                    {
                        Status = StatusCodes.Status500InternalServerError,
                        Type = exception.GetType().Name,
                        Title = "The server failed to upload data to one of the services.",
                    };
                    break;
                default:
                    result = new ProblemDetails
                    {
                        Status = StatusCodes.Status500InternalServerError,
                        Type = exception.GetType().Name,
                        Title = "An unexpected error occurred",
                    };
                    break;
            }
            context.Response.StatusCode = result.Status.Value;
            await context.Response.WriteAsJsonAsync(result);
        }
    }
}
