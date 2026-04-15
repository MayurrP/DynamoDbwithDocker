using Microsoft.AspNetCore.Mvc;
using RegionpocApi.Models;
using RegionpocApi.Repositories;

namespace RegionpocApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RegionsController : ControllerBase
    {
        private readonly IRegionRepository _repository;

        public RegionsController(IRegionRepository repository)
        {
            _repository = repository;
        }

        // GET api/regions
        // Returns all regions from DynamoDB
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var regions = await _repository.GetAllAsync();
            return Ok(regions);
        }

        // GET api/regions/{id}
        // Returns a single region by RegionId
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var region = await _repository.GetByIdAsync(id);

            if (region == null)
                return NotFound(new { message = $"Region with id '{id}' not found." });

            return Ok(region);
        }

        // POST api/regions
        // Creates a new region. RegionId must be provided in the body.
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Region region)
        {
            if (string.IsNullOrWhiteSpace(region.RegionId))
                return BadRequest(new { message = "RegionId is required." });

            // Check if region already exists
            var existing = await _repository.GetByIdAsync(region.RegionId);
            if (existing != null)
                return Conflict(new { message = $"Region with id '{region.RegionId}' already exists." });

            await _repository.CreateAsync(region);

            // Return 201 Created with location header
            return CreatedAtAction(nameof(GetById), new { id = region.RegionId }, region);
        }

        // PUT api/regions/{id}
        // Updates an existing region by RegionId
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] Region region)
        {
            // Ensure the URL id matches the body id
            if (id != region.RegionId)
                return BadRequest(new { message = "RegionId in URL and body must match." });

            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                return NotFound(new { message = $"Region with id '{id}' not found." });

            await _repository.UpdateAsync(region);

            return Ok(region);
        }

        // POST api/regions/bulk
        // Creates multiple regions in a single request (max 25 per DynamoDB batch)
        [HttpPost("bulk")]
        public async Task<IActionResult> BulkInsert([FromBody] List<Region> regions)
        {
            if (regions == null || regions.Count == 0)
                return BadRequest(new { message = "At least one region is required." });

            if (regions.Any(r => string.IsNullOrWhiteSpace(r.RegionId)))
                return BadRequest(new { message = "All regions must have a RegionId." });

            await _repository.BulkInsertAsync(regions);

            return StatusCode(201, regions);
        }

        // PUT api/regions/bulk
        // Updates multiple existing regions in a single request
        [HttpPut("bulk")]
        public async Task<IActionResult> BulkUpdate([FromBody] List<Region> regions)
        {
            if (regions == null || regions.Count == 0)
                return BadRequest(new { message = "At least one region is required." });

            if (regions.Any(r => string.IsNullOrWhiteSpace(r.RegionId)))
                return BadRequest(new { message = "All regions must have a RegionId." });

            await _repository.BulkUpdateAsync(regions);

            return Ok(regions);
        }

        // DELETE api/regions/{id}
        // Deletes a region by RegionId
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                return NotFound(new { message = $"Region with id '{id}' not found." });

            await _repository.DeleteAsync(id);

            return NoContent();
        }
    }
}
