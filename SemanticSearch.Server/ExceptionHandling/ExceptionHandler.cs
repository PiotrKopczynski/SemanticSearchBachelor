using Aspose.Words;
using Azure;
using Azure.Identity;
using iText.Bouncycastle.Crypto;
using iText.Kernel.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Polly;
using Polly.Retry;
using SemanticSearch.Server.CustomExceptions;
using System.ComponentModel;
using System.Security.Authentication;

namespace SemanticSearch.Server.ExceptionHandling
{
    public class ExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<ExceptionHandler> _logger;

        public ExceptionHandler(ILogger<ExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> ExecuteWithExceptionHandling(Func<Task<IActionResult>> operation, string logMessage, params object?[] logParameters)
        {
            try
            {
                return await operation();
            }
            catch (UnsupportedDocumentException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult(e.Message)
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
            catch (NotSupportedException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("The uploaded document is invalid")
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
            catch (UnsupportedFileFormatException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("The format of the uploaded MS Word document is not supported")
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
            catch (PdfException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("The uploaded PDF document is invalid")
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
            catch (RequestFailedException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                if (e.Status == 404)
                {
                    return new ObjectResult("The requested data was not found.")
                    {
                        StatusCode = StatusCodes.Status404NotFound
                    };
                }
                return new ObjectResult("A service failed to process the request.")
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
            catch (Exception e) when (e is AuthenticationException || e is AuthenticationFailedException || e is LicenseException || e is HttpRequestException)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("A service was unavailable while processing the request.")
                {
                    StatusCode = StatusCodes.Status503ServiceUnavailable
                };
            }
            catch (TimeoutException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("The request to one of the services timed out.")
                {
                    StatusCode = StatusCodes.Status408RequestTimeout
                };
            }
            catch (ArgumentException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("The input from the the request is not valid.")
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
            catch (FileNotFoundException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("Could not find the file.")
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
            catch (IOException e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("Could not handle the input from the request.")
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }
            catch (Exception e)
            {
                _logger.LogError(e, logMessage, logParameters);
                return new ObjectResult("An unexpected server error occurred.")
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }
   
        public async Task<bool> SafeDelete(Func<Task> deleteTask, string logMessage, string id, AsyncRetryPolicy retryPolicy)
        {
            try
            {
                await retryPolicy.ExecuteAsync(deleteTask);
                return true;
            }
            catch (Exception e)
            {
                // TODO: Escalate to manual deletion if an exception was thrown here
                _logger.LogError(e, logMessage, id);
                return false;
            }
        }

        public async Task<bool> SafeDelete(Func<Task<bool>> deleteTask, string logMessage, string id, AsyncRetryPolicy retryPolicy)
        {
            try
            {
                return await retryPolicy.ExecuteAsync(deleteTask);
            }
            catch (Exception e)
            {
                // TODO: Escalate to manual deletion if an exception was thrown here
                _logger.LogError(e, logMessage, id);
                return false;
            }
        }

        public async Task<bool> SafeUpdateDocumentVersion(Func<Task> updateTask, string logMessage, params object?[] logParameters)
        {
            // Retry policy that will retry the call twice. The delay is calculated as 2 to the power of
            // the retry attempt number in seconds.
            var retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(2, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

            try
            {
                await retryPolicy.ExecuteAsync(updateTask);
                return true;
            }
            catch (Exception e)
            {
                // TODO: Escalate to manual update if an exception was thrown here
                _logger.LogError(e, logMessage, logParameters);
                return false;
            }
        }
    }
}
