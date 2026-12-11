namespace SecurePR.Api.Middleware;

public class RawBodyMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Request.EnableBuffering();
        using var ms = new MemoryStream();
        await context.Request.Body.CopyToAsync(ms);
        context.Items["RawBody"] = ms.ToArray();
        context.Request.Body.Position = 0;
        await next(context);
    }
}
