namespace ArcheryDisplay.Extensions;

public static class StaticAssetsManifestResolver
{
    public static void MapDisplayStaticAssets(this WebApplication app, string contentRoot)
    {
        app.MapStaticAssets();
    }
}
