using Microsoft.EntityFrameworkCore;
using Redis_Implimentaion.Redis;

namespace Redis_Implimentaion.Models
{
    public class DefaultCacheProvider<TEntity, TDto> : ICachableProvider
    where TEntity : class, ICachable
    where TDto : ICachable, new()
    {
        public Type EntityType => typeof(TEntity);

        public async Task<IEnumerable<ICachable>> GetCacheAsync(DbContext? context, CancellationToken cancellationToken = default)
        {
            if (context == null)
                return Array.Empty<ICachable>();

            // Simple projection from entity to DTO
            var query = context.Set<TEntity>().AsNoTracking();

            var list = await query
                .Select(e => new TDto()) 
                .ToListAsync(cancellationToken);

            return list.Cast<ICachable>();
        }
    }
    public interface ICachableProvider
    {
        Type EntityType { get; }
        Task<IEnumerable<ICachable>> GetCacheAsync(DbContext? context, CancellationToken cancellationToken = default);
    }

    public class Project : ICachable
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public DateTime StartDate { get; set; }
    }
    public class ProjectDto : ICachable
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
    }
    public class ProjectCacheProvider : ICachableProvider
    {


        public Type EntityType => typeof(Project);

        public async Task<IEnumerable<ICachable>> GetCacheAsync(DbContext? context, CancellationToken cancellationToken = default)
        {
            var data = await context.Set<Project>()
                                         .AsNoTracking()
                                         .Select(p => new ProjectDto
                                         {
                                             Id = p.Id,
                                             Title = p.Title
                                         })
                                         .ToListAsync(cancellationToken);
            return data;
        }
        // Student entity
        public class Student : ICachable
        {
            public int Id { get; set; }
            public string Name { get; set; } = null!;
            public DateTime EnrollmentDate { get; set; }
        }

        // Student DTO
        public class StudentDto : ICachable
        {
            public int Id { get; set; }
            public string Name { get; set; } = null!;
            public DateTime EnrollmentDate { get; set; }
        }

        public class StudentCacheProvider : ICachableProvider
        {
            public Type EntityType => typeof(Student);

            public async Task<IEnumerable<ICachable>> GetCacheAsync(DbContext? context, CancellationToken cancellationToken = default)
            {
                if (context == null)
                    return Array.Empty<ICachable>();

                // Fetch students from the database and map to DTO
                var data = await context.Set<Student>()
                                        .AsNoTracking()
                                        .Select(s => new StudentDto
                                        {
                                            Id = s.Id,
                                            Name = s.Name,
                                            EnrollmentDate = s.EnrollmentDate
                                        })
                                        .Cast<ICachable>()
                                        .ToListAsync(cancellationToken);

                return data;
            }
        }
    }
}