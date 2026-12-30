using System.Security.Cryptography;
using System.Text;
using Amiki.Contracts.Desktop;
using Amiki.Desktop.Settings;

namespace Amiki.Desktop.Security;

/// <summary>
/// Any website you visit can try to call a program on your PC, so every request has to pass all of:
///   - it's addressed to this PC by number (a website can't point its own name at the helper);
///   - the browser says it comes from your Amiki;
///   - it carries the private code.
/// </summary>
public sealed class RequestGuard(RequestDelegate next, DesktopOptions options, DesktopSettingsFile settings)
{
    public async Task InvokeAsync(HttpContext http)
    {
        if (http.Request.Host.Host != "127.0.0.1" || http.Request.Headers.Origin != options.Origin)
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var headers = http.Response.Headers;
        headers.AccessControlAllowOrigin = options.Origin;
        headers.Vary = "Origin";
        headers.CacheControl = "no-store";

        // The browser asking whether Amiki may call at all, before the real request.
        if (HttpMethods.IsOptions(http.Request.Method))
        {
            headers.AccessControlAllowMethods = "GET, POST, PUT";
            headers.AccessControlAllowHeaders = $"{DesktopAddress.CodeHeader}, Content-Type";
            headers["Access-Control-Allow-Private-Network"] = "true";
            http.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        if (!HasCode(http.Request))
        {
            http.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        await next(http);
    }

    private bool HasCode(HttpRequest request) => CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(request.Headers[DesktopAddress.CodeHeader].ToString()),
        Encoding.UTF8.GetBytes(settings.Read().Code));
}
