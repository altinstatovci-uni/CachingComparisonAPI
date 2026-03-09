namespace CachingComparisonAPI.Configurations;

/// <summary>
/// Strongly-typed POCO bound to the "Redis" section of appsettings.json.
/// Injected via IOptions pattern to provide Redis connection details
/// throughout the application without magic strings.
/// </summary>
public class RedisConfiguration
{
    /// <summary>
    /// Redis connection string (e.g. "localhost:6379" or
    /// "redis.example.com:6380,password=secret,ssl=True").
    /// </summary>
    public string ConnectionString { get; set; } = "localhost:6379";
}
