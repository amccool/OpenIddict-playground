using IdentityBroker.Server.Services;

namespace IdentityBroker.Server.Middleware;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(
        RequestDelegate next,
        ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantResolver resolver,
        ITenantContext tenantContext)
    {
        // Try to resolve tenant from subdomain
        var host = context.Request.Host.Host;
        var tenant = await resolver.ResolveFromSubdomainAsync(host);

        // If not found via subdomain, try OAuth state parameter
        // (for callbacks from external IdPs)
        if (tenant == null && context.Request.Query.ContainsKey("state"))
        {
            var state = context.Request.Query["state"].ToString();
            tenant = await resolver.ResolveFromStateParameterAsync(state);

            if (tenant != null)
            {
                _logger.LogDebug("Resolved tenant from state parameter: {TenantId}", tenant.Id);
            }
        }

        if (tenant != null)
        {
            tenantContext.SetTenant(tenant);
            context.Items["TenantId"] = tenant.Id;
            context.Items["TenantSubdomain"] = tenant.Subdomain;
            _logger.LogDebug("Tenant context set: {TenantId} ({Subdomain})", tenant.Id, tenant.Subdomain);
        }
        else
        {
            _logger.LogDebug("No tenant resolved for host: {Host}", host);
        }

        await _next(context);
    }
}
