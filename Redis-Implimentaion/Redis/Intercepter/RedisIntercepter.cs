using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Redis_Implimentaion.Redis.Intercepter
{
    public class RedisSyncInterceptor : SaveChangesInterceptor
    {
        private readonly IRedisCacheService _redis;
        private readonly ILogger<RedisSyncInterceptor> _logger;

        private List<Type>? _changedEntityTypes;

        public RedisSyncInterceptor(IRedisCacheService redis, ILogger<RedisSyncInterceptor> logger)
        {
            _redis = redis;
            _logger = logger;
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

            // Cache to avoid repeated reflection
            var dbSetCache = new Dictionary<Type, Func<DbContext, IQueryable<ICachable>>>();

            foreach (var entityType in _changedEntityTypes)
            {
                var key = entityType.Name;

                var dbSet = context.GetType()
                                .GetMethod("Set", Type.EmptyTypes)?
                                .MakeGenericMethod(entityType)
                                .Invoke(context, null);

                // Convert to IQueryable<ICachable>
                var queryable = ((IQueryable)dbSet).Cast<ICachable>();

                var allEntities = await queryable.ToListAsync(cancellationToken).ConfigureAwait(false);

                await _redis.SetKeyAsync(key, allEntities).ConfigureAwait(false);
            }



            // Clear for next SaveChanges
            _changedEntityTypes = null;

            return result;
        }
    }
}
