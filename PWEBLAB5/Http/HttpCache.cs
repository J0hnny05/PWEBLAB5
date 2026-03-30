using System.Text.Json;

namespace PWEBLAB5.Http;

public class HttpCache
{
    private readonly string _cacheDirectory;
    private readonly Dictionary<string, CachedResponse> _memoryCache;
    private readonly int _defaultCacheDurationMinutes;

    public HttpCache(string cacheDirectory = ".cache", int defaultCacheDurationMinutes = 60)
    {
        _cacheDirectory = cacheDirectory;
        _defaultCacheDurationMinutes = defaultCacheDurationMinutes;
        _memoryCache = new Dictionary<string, CachedResponse>();

        // Create cache directory if it doesn't exist
        if (!Directory.Exists(_cacheDirectory))
        {
            Directory.CreateDirectory(_cacheDirectory);
        }

        LoadCacheFromDisk();
    }

    public CachedResponse? Get(string url)
    {
        if (_memoryCache.TryGetValue(url, out var cached))
        {
            if (!cached.IsExpired())
            {
                return cached;
            }
            else
            {
                // Remove expired cache
                _memoryCache.Remove(url);
                DeleteCacheFile(url);
            }
        }

        return null;
    }

    public void Set(string url, HttpResponse response)
    {
        var expiresAt = CalculateExpiration(response);

        var cached = new CachedResponse
        {
            Url = url,
            Response = response,
            CachedAt = DateTime.Now,
            ExpiresAt = expiresAt,
            ETag = response.ETag,
            LastModified = response.LastModified
        };

        _memoryCache[url] = cached;
        SaveCacheToDisk(cached);
    }

    private DateTime CalculateExpiration(HttpResponse response)
    {
        // Check Cache-Control header
        var cacheControl = response.CacheControl;
        if (!string.IsNullOrEmpty(cacheControl))
        {
            // Parse max-age directive
            var maxAgeMatch = System.Text.RegularExpressions.Regex.Match(
                cacheControl, @"max-age=(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            if (maxAgeMatch.Success && int.TryParse(maxAgeMatch.Groups[1].Value, out int maxAge))
            {
                return DateTime.Now.AddSeconds(maxAge);
            }

            // Check for no-cache or no-store
            if (cacheControl.Contains("no-cache", StringComparison.OrdinalIgnoreCase) ||
                cacheControl.Contains("no-store", StringComparison.OrdinalIgnoreCase))
            {
                return DateTime.Now; // Already expired
            }
        }

        // Check Expires header
        var expires = response.Expires;
        if (!string.IsNullOrEmpty(expires))
        {
            if (DateTime.TryParse(expires, out DateTime expiresDate))
            {
                return expiresDate;
            }
        }

        // Default: cache for specified duration
        return DateTime.Now.AddMinutes(_defaultCacheDurationMinutes);
    }

    private void LoadCacheFromDisk()
    {
        try
        {
            var cacheFiles = Directory.GetFiles(_cacheDirectory, "*.json");
            foreach (var file in cacheFiles)
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var cached = JsonSerializer.Deserialize<CachedResponse>(json);

                    if (cached != null && !cached.IsExpired())
                    {
                        _memoryCache[cached.Url] = cached;
                    }
                    else
                    {
                        // Delete expired cache file
                        File.Delete(file);
                    }
                }
                catch
                {
                    // Skip corrupted cache files
                }
            }
        }
        catch
        {
            // Ignore errors during cache loading
        }
    }

    private void SaveCacheToDisk(CachedResponse cached)
    {
        try
        {
            var fileName = GetCacheFileName(cached.Url);
            var filePath = Path.Combine(_cacheDirectory, fileName);
            var json = JsonSerializer.Serialize(cached, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(filePath, json);
        }
        catch
        {
            // Ignore errors during cache saving
        }
    }

    private void DeleteCacheFile(string url)
    {
        try
        {
            var fileName = GetCacheFileName(url);
            var filePath = Path.Combine(_cacheDirectory, fileName);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    private string GetCacheFileName(string url)
    {
        // Create a safe filename from URL
        var hash = ComputeHash(url);
        return $"cache_{hash}.json";
    }

    private string ComputeHash(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash)[..16]; // Use first 16 chars
    }

    public void Clear()
    {
        _memoryCache.Clear();

        try
        {
            var cacheFiles = Directory.GetFiles(_cacheDirectory, "*.json");
            foreach (var file in cacheFiles)
            {
                File.Delete(file);
            }
        }
        catch
        {
            // Ignore errors
        }
    }
}