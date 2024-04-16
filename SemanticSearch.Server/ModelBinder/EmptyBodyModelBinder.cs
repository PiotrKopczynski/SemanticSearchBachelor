using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SemanticSearch.Server.ModelBinder
{
    public class EmptyBodyModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            ArgumentNullException.ThrowIfNull(bindingContext);

            // Provide a default value for the model if the body is empty
            if (bindingContext.HttpContext.Request.ContentLength == 0)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }

            return Task.CompletedTask;
        }
    }
}
