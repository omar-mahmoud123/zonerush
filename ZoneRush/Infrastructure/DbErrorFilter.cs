using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.SqlClient;

namespace ZoneRush.Infrastructure;

/// <summary>
/// Spec 3.1a: never show a raw SQL error. Any SqlException thrown by a page handler is turned
/// into a friendly toast and the user is sent back to the page they were on.
/// </summary>
public class DbErrorFilter(ITempDataDictionaryFactory tempFactory, ILogger<DbErrorFilter> log) : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var executed = await next();
        if (executed.Exception is not SqlException ex || executed.ExceptionHandled) return;

        log.LogWarning(ex, "Database error on {Path}", context.HttpContext.Request.Path);
        executed.ExceptionHandled = true;

        // Errors about the values (constraints, lengths, conversions) vs. not reaching the server at all.
        int[] valueErrors = [547, 2627, 2601, 8152, 2628, 245, 8114, 242, 241, 8115, 515];
        var message = valueErrors.Contains(ex.Number)
            ? Msg.DbError
            : "ZoneRush can't reach its database right now. Make sure SQL Server is running, then try again.";

        var temp = tempFactory.GetTempData(context.HttpContext);
        var req = context.HttpContext.Request;
        if (HttpMethods.IsPost(req.Method))
        {
            temp["toast_err"] = message;
            var referer = req.Headers.Referer.ToString();
            var back = Uri.TryCreate(referer, UriKind.Absolute, out var u) && u.Host == req.Host.Host
                       && !u.Query.Contains("handler=", StringComparison.OrdinalIgnoreCase)
                ? u.PathAndQuery
                : req.Path.ToString();
            executed.Result = new LocalRedirectResult(back);
        }
        else
        {
            temp["error_detail"] = message;
            executed.Result = new RedirectToPageResult("/Error");
        }
    }
}
