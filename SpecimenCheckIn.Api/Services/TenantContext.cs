namespace SpecimenCheckIn.Api.Services;

public interface ITenantContext
{
    int LabId { get; }
}

public class HttpHeaderTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpHeaderTenantContext(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public int LabId
    {
        get
        {
            var ctx = _accessor.HttpContext;
            if (ctx == null) return 0; // design-time / migration path — bypasses filter
            var header = ctx.Request.Headers["X-Lab-Id"].FirstOrDefault();
            if (string.IsNullOrEmpty(header) || !int.TryParse(header, out var id) || id <= 0)
                throw new TenantContextException("Missing or invalid X-Lab-Id header.");
            return id;
        }
    }
}

public class StaticTenantContext : ITenantContext
{
    public StaticTenantContext(int labId) => LabId = labId;
    public int LabId { get; }
}

public class TenantContextException : Exception
{
    public TenantContextException(string message) : base(message) { }
}
