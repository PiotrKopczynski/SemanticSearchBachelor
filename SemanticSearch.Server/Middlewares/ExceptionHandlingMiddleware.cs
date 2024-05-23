using Microsoft.AspNetCore.Mvc;
using SemanticSearch.Server.CustomExceptions;

namespace SemanticSearch.Server.Middlewares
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

        /// <summary>
        /// Method required by the middleware pattern.
        /// </summary>
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception e) when (e is ApplicationConfigurationException || e is AzureStorageServiceException
                || e is ElasticSearchServiceException || e is GremlinServiceException)
            {
                throw; // Crash the application if these errors are encountered on startup.
            }
            catch (UserDatabaseException e)
            {
                _logger.LogError(e.Message, e.StackTrace, e.InnerException);
                throw; // Crash the application if this error occurs.
            }
            catch (Exception e)
            {
                await HandleExceptionAsync(context, e);
            }
        }

        /// <summary>
        /// Function for handling different types of exceptions that were caught globally.
        /// </summary>
        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            _logger.LogError(
            exception, "The exception was caught in the GlobalExceptionHandlerMiddleware.");
            LogInnerException(exception.InnerException);

            context.Response.ContentType = "application/json";

            ProblemDetails result;
            switch (exception)
            {
                // Add more cases here in the future if needed.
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

        /// <summary>
        /// Recursive function for logging all the inner exceptions of an exception.
        /// </summary>
        private void LogInnerException(Exception? exception)
        {
            if (exception == null)
                return;

            _logger.LogError(exception, "The inner exception was caught in the GlobalExceptionHandlerMiddleware.");

            LogInnerException(exception.InnerException);
        }
    }
}
