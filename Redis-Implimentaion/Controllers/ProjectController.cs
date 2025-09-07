namespace Redis_Implimentaion.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using Redis_Implimentaion.Data;
    using Redis_Implimentaion.Models;

    [ApiController]
    [Route("api/[controller]")]
    public class ProjectController : ControllerBase
    {
        private readonly IProjectRepository _repo;

        public ProjectController(IProjectRepository repo)
        {
            _repo = repo;
        }

        // GET: api/Project
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var projects = await _repo.GetAllAsync();
            return Ok(projects);
        }

        // GET: api/Project/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var project = await _repo.GetByIdAsync(id);
            if (project == null) return NotFound();
            return Ok(project);
        }

        // POST: api/Project
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Project project)
        {
            await _repo.AddAsync(project);
            return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
        }

        // PUT: api/Project/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] Project project)
        {
            if (id != project.Id) return BadRequest("Project ID mismatch");
            await _repo.UpdateAsync(project);
            return NoContent();
        }

        // DELETE: api/Project/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.DeleteAsync(id);
            return NoContent();
        }
    }

}
