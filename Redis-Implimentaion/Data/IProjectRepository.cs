using Microsoft.EntityFrameworkCore;
using Redis_Implimentaion.Models;
using Redis_Implimentaion.Redis;
using StackExchange.Redis;
using System.Net.Http;

namespace Redis_Implimentaion.Data
{
    public interface IProjectRepository
    {
        Task<Project?> GetByIdAsync(int id);
        Task<IReadOnlyList<Project>> GetAllAsync();
        Task AddAsync(Project project);
        Task UpdateAsync(Project project);
        Task DeleteAsync(int id);
    }
    public class ProjectRepository : IProjectRepository
    {
        private readonly EmployeeContext _context;
        private readonly IRedisCacheService _redis;
        private readonly HttpClient _httpClient;

        public ProjectRepository(EmployeeContext context, IRedisCacheService redis)
        {
            _context = context;
            _redis = redis;
        }

        public async Task<Project?> GetByIdAsync(int id)
        {
            return await _context.Set<Project>().FindAsync(id);
        }

        public async Task<List<Project>> GetProjectsFromApiAsync()
        {
            var response = await _httpClient.GetFromJsonAsync<List<Project>>("https://example.com/api/projects"); // for demo purpose only.
            return response ?? new List<Project>();
        }

        public async Task<IReadOnlyList<Project>> GetAllAsync()
        {
            return await _redis.GetOrLoadAllAsync(
                nameof(Project),
                 () => _context.Set<Project>().ToListAsync()
            );

        }
        public async Task AddAsync(Project project)
        {
            await _context.Set<Project>().AddAsync(project);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Project project)
        {
            _context.Set<Project>().Update(project);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var project = await GetByIdAsync(id);
            if (project != null)
            {
                _context.Set<Project>().Remove(project);
                await _context.SaveChangesAsync();
            }
        }
    }
}
