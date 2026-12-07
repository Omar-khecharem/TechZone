using Microsoft.AspNetCore.Mvc.Razor;

namespace TechZone.Infrastructure;

public sealed class FeatureViewLocationExpander : IViewLocationExpander
{
    private static readonly IReadOnlyDictionary<string, string> FeatureFolders =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Product"] = "Products",
            ["Order"] = "Orders"
        };

    public void PopulateValues(ViewLocationExpanderContext context)
    {
    }

    public IEnumerable<string> ExpandViewLocations(
        ViewLocationExpanderContext context,
        IEnumerable<string> viewLocations)
    {
        if (string.IsNullOrEmpty(context.AreaName) &&
            context.ControllerName is not null &&
            FeatureFolders.TryGetValue(context.ControllerName, out var folder))
        {
            yield return $"/Views/{folder}/{{0}}.cshtml";
        }

        foreach (var location in viewLocations)
        {
            yield return location;
        }
    }
}
