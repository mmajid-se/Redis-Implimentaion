namespace Redis_Implimentaion.Redis
{
    public interface ICachable
    {
        int Id { get; set; }
    }

    public interface IRedisCacheService
    {
        Task SetKeyAsync<T>(string key, IEnumerable<T> entities) where T : ICachable;
        Task<T?> GetOrLoadAsync<T>(string key, int entityId, Func<Task<T?>> dbFallback) where T : ICachable;
        Task<IReadOnlyList<T>> GetOrLoadAllAsync<T>(string key, Func<Task<List<T>>> dbFallback) where T : ICachable;
        Task<IReadOnlyList<T>> GetAllAsync<T>(string key) where T : ICachable;
        Task<long> CountAsync(string key);
    }
}
