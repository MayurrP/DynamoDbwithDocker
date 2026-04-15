namespace RegionpocApi.Models
{
    // Represents a Region stored in DynamoDB
    public class Region
    {
        // Primary key - unique identifier for each region
        public string RegionId { get; set; } = string.Empty;

        // Name of the region e.g. "North America"
        public string RegionName { get; set; } = string.Empty;

        // Country the region belongs to e.g. "USA"
        public string Country { get; set; } = string.Empty;

        // Whether this region is currently active
        public bool IsActive { get; set; } = true;
    }
}
