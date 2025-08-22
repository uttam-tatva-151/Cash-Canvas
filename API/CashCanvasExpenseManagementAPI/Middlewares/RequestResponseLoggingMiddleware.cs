using Microsoft.AspNetCore.Http;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System;
using Microsoft.Extensions.Primitives;

public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly string LogDirectory = "Logs";
    private static readonly string LogFilePath = Path.Combine(LogDirectory, $"requests-responses-{DateTime.UtcNow:yyyyMMdd}.txt");

    public RequestResponseLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
        if (!Directory.Exists(LogDirectory))
            Directory.CreateDirectory(LogDirectory);
    }

    public async Task Invoke(HttpContext context)
    {
        // Log Request
        context.Request.EnableBuffering();
        string requestBody = await new StreamReader(context.Request.Body).ReadToEndAsync();
        context.Request.Body.Position = 0;

        string requestLog = FormatRequestLog(context, requestBody);
        await AppendLogAsync(requestLog);

        // Log Response
        Stream originalBodyStream = context.Response.Body;
        using MemoryStream responseBody = new ();
        context.Response.Body = responseBody;

        await _next(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        string responseText = await new StreamReader(context.Response.Body).ReadToEndAsync();
        context.Response.Body.Seek(0, SeekOrigin.Begin);

        string responseLog = FormatResponseLog(context, responseText);
        await AppendLogAsync(responseLog);

        await responseBody.CopyToAsync(originalBodyStream);
    }

    private static async Task AppendLogAsync(string log)
    {
        await File.AppendAllTextAsync(LogFilePath, log + Environment.NewLine, Encoding.UTF8);
    }

    private static string FormatRequestLog(HttpContext context, string body)
    {
        StringBuilder headers = new ();
        foreach (KeyValuePair<string, StringValues> header in context.Request.Headers)
        {
            headers.AppendLine($"      {header.Key}: {header.Value}");
        }

        string formatted =
$@"╔═══════════════════════════════════════════════════════╗
║                 [HTTP REQUEST LOG]                    ║
╠═══════════════════════════════════════════════════════╣
║ Timestamp : {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} UTC
║ Method    : {context.Request.Method}
║ Path      : {context.Request.Path}{context.Request.QueryString}
║ Headers   :
{headers.ToString().TrimEnd()}
║ Body      :
{(string.IsNullOrWhiteSpace(body) ? "[no body]" : body)}
╚═══════════════════════════════════════════════════════╝
";
        return formatted;
    }

    private static string FormatResponseLog(HttpContext context, string body)
    {
        StringBuilder headers = new ();
        foreach (KeyValuePair<string, StringValues> header in context.Response.Headers)
        {
            headers.AppendLine($"      {header.Key}: {header.Value}");
        }

        string formatted =
$@"╔═══════════════════════════════════════════════════════╗
║                 [HTTP RESPONSE LOG]                   ║
╠═══════════════════════════════════════════════════════╣
║ Timestamp  : {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff} UTC
║ StatusCode : {context.Response.StatusCode}
║ Headers    :
{headers.ToString().TrimEnd()}
║ Body       :
{(string.IsNullOrWhiteSpace(body) ? "[no body]" : body)}
╚═══════════════════════════════════════════════════════╝
";
        return formatted;
    }
}