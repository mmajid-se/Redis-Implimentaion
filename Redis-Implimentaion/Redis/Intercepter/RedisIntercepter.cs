using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Redis_Implimentaion.Models;
using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace Redis_Implimentaion.Redis.Intercepter
{
    public class RedisSyncInterceptor : SaveChangesInterceptor
    {
        private readonly IRedisCacheService _redis;
        private readonly ILogger<RedisSyncInterceptor> _logger;
        private readonly IServiceProvider _serviceProvider;

        private List<Type>? _changedEntityTypes;

        private static readonly ConcurrentDictionary<Type, Func<DbContext, IQueryable<ICachable>>> _dbSetCache = new();

        private static Func<DbContext, IQueryable<ICachable>> GetDbSetAccessor(Type entityType)
        {
            return _dbSetCache.GetOrAdd(entityType, type =>
            {
                var method = typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!.MakeGenericMethod(type);
                var ctxParam = Expression.Parameter(typeof(DbContext), "ctx");
                var call = Expression.Call(ctxParam, method);
                var cast = Expression.Call(typeof(Queryable), nameof(Queryable.Cast), new[] { typeof(ICachable) }, call);
                return Expression.Lambda<Func<DbContext, IQueryable<ICachable>>>(cast, ctxParam).Compile();
            });
        }



        public RedisSyncInterceptor(IRedisCacheService redis, ILogger<RedisSyncInterceptor> logger, IServiceProvider serviceProvider)
        {
            _redis = redis;
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
        {
            var context = eventData.Context;
            if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

            _changedEntityTypes = context.ChangeTracker.Entries()
                .Where(e => e.Entity is ICachable &&
                            (e.State == EntityState.Added ||
                             e.State == EntityState.Modified ||
                             e.State == EntityState.Deleted))
                .Select(e => e.Entity.GetType())
                .Distinct()
                .ToList();

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            var context = eventData.Context;
            if (context == null || _changedEntityTypes == null || !_changedEntityTypes.Any())
                return result;

            var _providers = _serviceProvider.GetServices<ICachableProvider>();

            var providerMap = _providers.ToDictionary(p => p.EntityType, p => p);


            foreach (var entityType in _changedEntityTypes)
            {

                if (!providerMap.TryGetValue(entityType, out var cachableProvider))
                {
                    
                    var defaultProviderType = typeof(DefaultCacheProvider<,>).MakeGenericType(entityType, entityType);
                    cachableProvider = (ICachableProvider)Activator.CreateInstance(defaultProviderType)!;
                }

                var data = await cachableProvider.GetCacheAsync(context, cancellationToken);
                await _redis.SetKeyAsync(entityType.Name, data).ConfigureAwait(false);
            }
            _changedEntityTypes = null;

            return result;
        }
    }
}
