using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;
using System.Text.Json;

namespace Redis_Implimentaion.Redis
{
    public class RedisCacheService : IRedisCacheService
    {
        private readonly IDatabase _db;

        public RedisCacheService(IConnectionMultiplexer connection)
        {
            _db = connection.GetDatabase();
        }

        public async Task SetKeyAsync<T>(string key, IEnumerable<T> entities, TimeSpan? expiration = null) where T : ICachable
        {
            
            var entries = entities
             .Select(e => new HashEntry(
                 e.Id.ToString(),
                 JsonSerializer.Serialize(e, e.GetType())  
             ))
            .ToArray();

            await _db.KeyDeleteAsync(key);

            if (entries.Any()) 
            {
                await _db.HashSetAsync(key, entries);
                await _db.KeyExpireAsync(key, expiration ?? TimeSpan.FromMinutes(5));
            }
                
        }

        public async Task<T?> GetOrLoadAsync<T>(string key, int entityId, Func<Task<T?>> fallback) where T : ICachable
        {
            var cachedValue = await _db.HashGetAsync(key, entityId.ToString());
            if (cachedValue.HasValue)
                return JsonSerializer.Deserialize<T>(cachedValue!);

            var entity = await fallback();
            if (entity != null)
            {
                await _db.HashSetAsync(key, entity.Id.ToString(), JsonSerializer.Serialize(entity));
            }

            return entity;
        }

        public async Task<IReadOnlyList<T>> GetOrLoadAllAsync<T>(string key, Func<Task<List<T>>> dbFallback) where T : ICachable
        {
            var values = await _db.HashGetAllAsync(key);
            if (values.Length > 0)
                return values.Select(v => JsonSerializer.Deserialize<T>(v.Value!)!).ToList();

            var entities = await dbFallback();
            if (entities.Any())
            {
                await SetKeyAsync(key, entities);
            }

            return entities;
        }

        public async Task<IReadOnlyList<T>> GetAllAsync<T>(string key) where T : ICachable
        {
            var values = await _db.HashGetAllAsync(key);
            return values.Select(v => JsonSerializer.Deserialize<T>(v.Value!)!).ToList();
        }

        public async Task<long> CountAsync(string key)
        {
            return await _db.HashLengthAsync(key);
        }
    }


}

