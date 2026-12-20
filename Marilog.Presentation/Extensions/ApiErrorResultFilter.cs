using Marilog.Contracts.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net;

namespace Marilog.Presentation.Extensions
{
    // Turns every error result a controller returns (NotFound(), BadRequest("..."), Problem(...), Unauthorized() ...)
    // into the same ApiErrorResponse shape the ErrorHandlerMiddleware writes for exceptions.
    // Results that are already ApiResponse<T> / ApiErrorResponse are left as they are.
    public sealed class ApiErrorResultFilter : IAlwaysRunResultFilter
    {
        public void OnResultExecuting(ResultExecutingContext context)
        {
            switch (context.Result)
            {
                case ObjectResult { StatusCode: >= 400 } obj when !IsApiResponse(obj.Value):
                    context.Result = Error(obj.StatusCode.Value, MessageOf(obj.Value));
                    break;

                case StatusCodeResult { StatusCode: >= 400 } code:
                    context.Result = Error(code.StatusCode, null);
                    break;
            }
        }

        public void OnResultExecuted(ResultExecutedContext context) { }

        private static ObjectResult Error(int statusCode, string? message) =>
            new(new ApiErrorResponse
            {
                Success = false,
                Message = message ?? DefaultMessage(statusCode),
                ErrorCode = ((HttpStatusCode)statusCode).ToString()
            })
            { StatusCode = statusCode };

        private static string? MessageOf(object? value) => value switch
        {
            null => null,
            string s => s,
            ProblemDetails pd => pd.Detail ?? pd.Title,
            // anonymous objects such as new { message = "..." }
            _ => value.GetType().GetProperty("message")?.GetValue(value) as string
              ?? value.GetType().GetProperty("Message")?.GetValue(value) as string
        };

        private static string DefaultMessage(int statusCode) => statusCode switch
        {
            400 => "The request is not valid.",
            401 => "Your session has expired. Please sign in again.",
            403 => "You don't have permission to do this.",
            404 => "The requested record was not found.",
            _ => "Request failed."
        };

        private static bool IsApiResponse(object? value)
        {
            for (var t = value?.GetType(); t is not null; t = t.BaseType)
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ApiResponse<>))
                    return true;
            return false;
        }
    }
}