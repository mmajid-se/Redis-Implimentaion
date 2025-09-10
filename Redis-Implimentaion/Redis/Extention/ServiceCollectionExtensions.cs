using Redis_Implimentaion.Models;
using static Redis_Implimentaion.Models.ProjectCacheProvider;

namespace Redis_Implimentaion.Redis.Extention
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCachableProviders(this IServiceCollection services)
        {
            // Register each provider as a singleton or scoped, depending on your use case
            services.AddSingleton<ICachableProvider, ProjectCacheProvider>();
            services.AddSingleton<ICachableProvider, StudentCacheProvider>();


            // Add more providers here if needed

            return services;
        }
    }
}
