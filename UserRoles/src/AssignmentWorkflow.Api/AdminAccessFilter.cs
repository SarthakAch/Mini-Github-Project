using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace AssignmentWorkflow.Api;

/// <summary>Restricts user management to callers with the configured administrator credential.</summary>
public sealed class AdminAccessFilter : IEndpointFilter
{
    private readonly byte[] expectedHash;

    /// <summary>Creates the filter from validated configuration.</summary>
    public AdminAccessFilter(IOptions<AdminAccessOptions> options)
    {
        expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(options.Value.Key));
    }

    /// <summary>Rejects missing or incorrect credentials before invoking the handler.</summary>
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var headers = context.HttpContext.Request.Headers;
        if (!headers.TryGetValue(AdminAccessOptions.HeaderName, out var supplied) || supplied.Count != 1)
        {
            return Results.Unauthorized();
        }
        var suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(supplied.ToString()));
        if (!CryptographicOperations.FixedTimeEquals(suppliedHash, expectedHash))
        {
            return Results.Unauthorized();
        }
        return await next(context);
    }
}
