using Microsoft.EntityFrameworkCore;
using Redis_Implimentaion.Models;
using System;

namespace Redis_Implimentaion.Data
{
    public class EmployeeContext : DbContext
    {
        public DbSet<Project> Projects { get; set; }

        public EmployeeContext(DbContextOptions<EmployeeContext> options) : base(options) { 

        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
        }
    }
}
