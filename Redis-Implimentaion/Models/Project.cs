using Redis_Implimentaion.Redis;

namespace Redis_Implimentaion.Models
{
    public class Project : ICachable
    {
        public int Id { get; set; }           
        public string Title { get; set; } = null!;  
        public DateTime StartDate { get; set; }     
    }
}
