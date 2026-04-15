using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Options;
using RegionpocApi.Models;
using RegionpocApi.Settings;

namespace RegionpocApi.Repositories
{
    // Handles all DynamoDB operations for Regions
    public class RegionRepository(IAmazonDynamoDB dynamoDb, IOptions<DynamoDbSettings> settings)
        : IRegionRepository
    {
        private readonly string _tableName = settings.Value.TableName;

        // GET ALL - Scan the entire Regions table
        public async Task<List<Region>> GetAllAsync()
        {
            var request = new ScanRequest
            {
                TableName = _tableName
            };

            var response = await dynamoDb.ScanAsync(request);

            // Map each DynamoDB item (dictionary) to a Region object
            return response.Items.Select(MapToRegion).ToList();
        }

        // GET BY ID - Fetch a single region by its RegionId
        public async Task<Region?> GetByIdAsync(string regionId)
        {
            var request = new GetItemRequest
            {
                TableName = _tableName,
                Key = new Dictionary<string, AttributeValue>
                {
                    { "RegionId", new AttributeValue { S = regionId } }
                }
            };

            var response = await dynamoDb.GetItemAsync(request);

            // If item not found, return null
            if (!response.IsItemSet)
                return null;

            return MapToRegion(response.Item);
        }

        // CREATE - Put a new Region item into DynamoDB
        public async Task CreateAsync(Region region)
        {
            var request = new PutItemRequest
            {
                TableName = _tableName,
                Item = MapToAttributes(region)
            };

            await dynamoDb.PutItemAsync(request);
        }

        // UPDATE - Overwrite the existing item with new values (same as create in DynamoDB)
        public async Task UpdateAsync(Region region)
        {
            var request = new PutItemRequest
            {
                TableName = _tableName,
                Item = MapToAttributes(region)
            };

            await dynamoDb.PutItemAsync(request);
        }

        // BULK INSERT - Write up to 25 items per BatchWriteItem request
        public async Task BulkInsertAsync(List<Region> regions)
        {
            // DynamoDB BatchWriteItem supports a maximum of 25 requests per call
            const int batchSize = 25;

            for (int i = 0; i < regions.Count; i += batchSize)
            {
                var batch = regions.Skip(i).Take(batchSize)
                    .Select(r => new WriteRequest
                    {
                        PutRequest = new PutRequest { Item = MapToAttributes(r) }
                    }).ToList();

                var request = new BatchWriteItemRequest
                {
                    RequestItems = new Dictionary<string, List<WriteRequest>>
                    {
                        { _tableName, batch }
                    }
                };

                await dynamoDb.BatchWriteItemAsync(request);
            }
        }

        // BULK UPDATE - Overwrite existing items in batches (same as bulk insert in DynamoDB)
        public async Task BulkUpdateAsync(List<Region> regions)
        {
            await BulkInsertAsync(regions);
        }

        // DELETE - Remove a region by its RegionId
        public async Task DeleteAsync(string regionId)
        {
            var request = new DeleteItemRequest
            {
                TableName = _tableName,
                Key = new Dictionary<string, AttributeValue>
                {
                    { "RegionId", new AttributeValue { S = regionId } }
                }
            };

            await dynamoDb.DeleteItemAsync(request);
        }

        // --- Helper: Convert DynamoDB item dictionary to Region model ---
        private static Region MapToRegion(Dictionary<string, AttributeValue> item)
        {
            return new Region
            {
                RegionId   = item.TryGetValue("RegionId",   out var id)     ? id.S   : string.Empty,
                RegionName = item.TryGetValue("RegionName", out var name)   ? name.S : string.Empty,
                Country    = item.TryGetValue("Country",    out var country) ? country.S : string.Empty,
                IsActive   = item.TryGetValue("IsActive",   out var active) && active.BOOL
            };
        }

        // --- Helper: Convert Region model to DynamoDB attribute dictionary ---
        private static Dictionary<string, AttributeValue> MapToAttributes(Region region)
        {
            return new Dictionary<string, AttributeValue>
            {
                { "RegionId",   new AttributeValue { S    = region.RegionId } },
                { "RegionName", new AttributeValue { S    = region.RegionName } },
                { "Country",    new AttributeValue { S    = region.Country } },
                { "IsActive",   new AttributeValue { BOOL = region.IsActive } }
            };
        }
    }
}
