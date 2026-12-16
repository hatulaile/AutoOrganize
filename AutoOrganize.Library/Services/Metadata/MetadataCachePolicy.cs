using Microsoft.Extensions.Caching.Memory;

namespace AutoOrganize.Library.Services.Metadata;

internal static class MetadataCachePolicy
{
    public static IMemoryCache CreateCache() => new MemoryCache(new MemoryCacheOptions
    {
        SizeLimit = 1000,
        CompactionPercentage = 0.2
    });

    public static readonly MemoryCacheEntryOptions ShortLived = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
        Size = 1
    };

    public static MemoryCacheEntryOptions CreateDetailOptions() => new()
    {
        SlidingExpiration = TimeSpan.FromMinutes(10),
        AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(30),
        Size = 1
    };
}
