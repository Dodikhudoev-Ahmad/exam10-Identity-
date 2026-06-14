namespace WebApi.Middleware
{
    public class LoggingMiddleware(RequestDelegate next, ILogger<LoggingMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            logger.LogInformation("Запрос: {Method} {Path}", context.Request.Method, context.Request.Path);

            await next(context);

            logger.LogInformation("Ответ: {StatusCode} для {Path}", context.Response.StatusCode, context.Request.Path);
        }
    }
}