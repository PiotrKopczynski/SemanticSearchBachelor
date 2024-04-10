using Microsoft.AspNetCore.Mvc;
using Polly.Retry;

namespace SemanticSearch.Server.ExceptionHandling
{
    public interface IExceptionHandler
    {
        /// <summary>
        /// Method for wrapping a part of code in exception handling. The wrapped code must always return an IActionResult. In the case
        /// where the wrapped code does not return a IActionResult, and it ran successfully, add a "return Ok();" statement at the end.
        /// Upon investigating whether resulting data inside an OkObjectResult and then extracting it in the endpoint would 
        /// significantly affect performance, I found no indication of this.
        /// </summary>
        Task<IActionResult> ExecuteWithExceptionHandling(Func<Task<IActionResult>> operation, string logMessage, params object?[] logParameters);
        /// <summary>
        /// Function for completing one of the deletion operations. This method includes retries of the deletions.
        /// </summary>
        /// <returns>
        /// A boolean value that is true if the whole document deletion was successful, and false otherwise.
        /// </returns>
        Task<bool> SafeDelete(Func<Task> deleteTask, string logMessage, string id, AsyncRetryPolicy retryPolicy);
        Task<bool> SafeDelete(Func<Task<bool>> deleteTask, string logMessage, string id, AsyncRetryPolicy retryPolicy);
        /// <summary>
        /// Function for updating a documents version control properties. This method includes retries of the update.
        /// </summary>
        /// <returns>
        /// A boolean value that is true if the update was successful, and false otherwise.
        /// </returns>
        Task<bool> SafeUpdateDocumentVersion(Func<Task> updateTask, string logMessage, params object?[] logParameters);
    }
}
