using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using TechZone.Interfaces;
using TechZone.Models.Recommendations;

namespace TechZone.Services;

public sealed class MagicSessionContextStore : IMagicSessionContextStore
{
    private const string SessionKey = "TechZoneMagic.Context";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpContextAccessor _httpContextAccessor;

    public MagicSessionContextStore(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public MagicSessionContext? Get()
    {
        var session = _httpContextAccessor.HttpContext?.Session;

        if (session is null)
        {
            return null;
        }

        string? json;

        try
        {
            json = session.GetString(SessionKey);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        MagicSessionContext? context;

        try
        {
            context = JsonSerializer.Deserialize<MagicSessionContext>(json, SerializerOptions);
        }
        catch (JsonException)
        {
            Clear();
            return null;
        }

        if (context is null || !IsValid(context))
        {
            Clear();
            return null;
        }

        var currentUserId = GetCurrentUserId();

        if (context.OwnerUserId is not null &&
            !string.Equals(context.OwnerUserId, currentUserId, StringComparison.Ordinal))
        {
            Clear();
            return null;
        }

        return context;
    }

    public void Set(MagicSessionContext context)
    {
        var session = _httpContextAccessor.HttpContext?.Session;

        if (session is null)
        {
            return;
        }

        context.OwnerUserId = GetCurrentUserId() ?? context.OwnerUserId;
        context.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            session.SetString(
                SessionKey,
                JsonSerializer.Serialize(context, SerializerOptions));
        }
        catch (InvalidOperationException)
        {
            Clear();
        }
    }

    public void Clear()
    {
        try
        {
            _httpContextAccessor.HttpContext?.Session?.Remove(SessionKey);
        }
        catch (InvalidOperationException)
        {
        }
    }

    private string? GetCurrentUserId()
    {
        return _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private static bool IsValid(MagicSessionContext context)
    {
        if (string.IsNullOrWhiteSpace(context.OriginalRequest.Need) ||
            context.OriginalRequest.Need.Length > 500)
        {
            return false;
        }

        if (context.OriginalRequest.Budget is <= 0 or > 1000000m ||
            context.CurrentBudget is <= 0 or > 1000000m)
        {
            return false;
        }

        if (context.CurrentResult is null ||
            context.CurrentResult.Products.Count > 5)
        {
            return false;
        }

        return context.CurrentResult.Products.All(product =>
            product.ProductId > 0 &&
            product.Price >= 0m &&
            product.Stock >= 0);
    }
}
