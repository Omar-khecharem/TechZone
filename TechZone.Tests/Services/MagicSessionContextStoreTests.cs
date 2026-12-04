using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using TechZone.Models.Recommendations;
using TechZone.Services;

namespace TechZone.Tests.Services;

public sealed class MagicSessionContextStoreTests
{
    private const string SessionKey = "TechZoneMagic.Context";

    [Fact]
    public void SetPuisGet_ConserveLeContexteEtLeProprietaire()
    {
        var session = new TestSession();
        var httpContext = new DefaultHttpContext
        {
            User = CreateUser("user-1")
        };
        httpContext.Session = session;

        var store = new MagicSessionContextStore(new HttpContextAccessor
        {
            HttpContext = httpContext
        });

        store.Set(CreateContext());

        var loaded = store.Get();

        Assert.NotNull(loaded);
        Assert.Equal("Un ordinateur portable pour les etudes", loaded.OriginalRequest.Need);
        Assert.Equal(1500m, loaded.CurrentBudget);
        Assert.Equal("user-1", loaded.OwnerUserId);
        var product = Assert.Single(loaded.CurrentResult.Products);
        Assert.Equal(1, product.ProductId);
        Assert.Equal(1200m, product.Price);
    }

    [Fact]
    public void Get_EffaceLeContexteSiLeProprietaireEstDifferent()
    {
        var session = new TestSession();
        var httpContext = new DefaultHttpContext
        {
            User = CreateUser("user-1")
        };
        httpContext.Session = session;

        var store = new MagicSessionContextStore(new HttpContextAccessor
        {
            HttpContext = httpContext
        });

        store.Set(CreateContext());
        httpContext.User = CreateUser("user-2");

        var loaded = store.Get();

        Assert.Null(loaded);
        Assert.False(session.TryGetValue(SessionKey, out _));
    }

    [Fact]
    public void Get_EffaceLeContexteSiLeJsonEstInvalide()
    {
        var session = new TestSession();
        var httpContext = new DefaultHttpContext
        {
            User = CreateUser("user-1")
        };
        httpContext.Session = session;

        var store = new MagicSessionContextStore(new HttpContextAccessor
        {
            HttpContext = httpContext
        });

        session.Set(SessionKey, Encoding.UTF8.GetBytes("{ceci-n-est-pas-du-json"));

        var loaded = store.Get();

        Assert.Null(loaded);
        Assert.False(session.TryGetValue(SessionKey, out _));
    }

    [Fact]
    public void Get_EffaceLeContexteSiLeBudgetEstInvalide()
    {
        var session = new TestSession();
        var httpContext = new DefaultHttpContext
        {
            User = CreateUser("user-1")
        };
        httpContext.Session = session;

        var store = new MagicSessionContextStore(new HttpContextAccessor
        {
            HttpContext = httpContext
        });

        var context = CreateContext();
        context.CurrentBudget = 0m;
        store.Set(context);

        var loaded = store.Get();

        Assert.Null(loaded);
        Assert.False(session.TryGetValue(SessionKey, out _));
    }

    private static MagicSessionContext CreateContext()
    {
        return new MagicSessionContext
        {
            OriginalRequest = new MagicRequest
            {
                Need = "Un ordinateur portable pour les etudes",
                Budget = 1500m
            },
            CurrentBudget = 1500m,
            CurrentCategoryId = 1,
            CurrentCategoryName = "Ordinateurs portables",
            CurrentResult = new RecommendationResult
            {
                Total = 1200m,
                Remaining = 300m,
                Products = new[]
                {
                    new RecommendationItem
                    {
                        ProductId = 1,
                        Name = "Portable Etude",
                        Price = 1200m,
                        Stock = 5,
                        Justification = "Correspond au besoin.",
                        Role = "Essentiel"
                    }
                }
            }
        };
    }

    private static ClaimsPrincipal CreateUser(string userId)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, userId) },
            "Test"));
    }

    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);

        public bool IsAvailable => true;

        public string Id { get; } = Guid.NewGuid().ToString("N");

        public IEnumerable<string> Keys => _values.Keys;

        public void Clear()
        {
            _values.Clear();
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void Remove(string key)
        {
            _values.Remove(key);
        }

        public void Set(string key, byte[] value)
        {
            _values[key] = value.ToArray();
        }

        public bool TryGetValue(string key, out byte[] value)
        {
            if (_values.TryGetValue(key, out var stored))
            {
                value = stored.ToArray();
                return true;
            }

            value = Array.Empty<byte>();
            return false;
        }
    }
}
