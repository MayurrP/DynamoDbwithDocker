using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using RegionpocApi.Settings;

namespace RegionpocApi.Infrastructure
{
    // Ensures the DynamoDB table exists on startup, with retry and exponential backoff
    public static class DynamoDbInitializer
    {
        private const int MaxAttempts = 5;

        public static async Task EnsureTableExistsAsync(IAmazonDynamoDB dynamoDb, DynamoDbSettings settings)
        {
            var attempt = 0;

            while (true)
            {
                attempt++;
                try
                {
                    var existingTables = await dynamoDb.ListTablesAsync();

                    if (existingTables.TableNames.Contains(settings.TableName))
                    {
                        Console.WriteLine($"[DynamoDB] Table '{settings.TableName}' already exists.");
                        return;
                    }

                    Console.WriteLine($"[DynamoDB] Creating table '{settings.TableName}'...");

                    var request = new CreateTableRequest
                    {
                        TableName = settings.TableName,

                        // Primary key attribute
                        AttributeDefinitions = new List<AttributeDefinition>
                        {
                            new AttributeDefinition
                            {
                                AttributeName = "RegionId",
                                AttributeType = ScalarAttributeType.S   // S = String
                            }
                        },

                        // RegionId as partition (hash) key
                        KeySchema = new List<KeySchemaElement>
                        {
                            new KeySchemaElement
                            {
                                AttributeName = "RegionId",
                                KeyType       = KeyType.HASH
                            }
                        },

                        // No need to manage throughput manually
                        BillingMode = BillingMode.PAY_PER_REQUEST
                    };

                    await dynamoDb.CreateTableAsync(request);

                    Console.WriteLine($"[DynamoDB] Table '{settings.TableName}' created successfully.");
                    return;
                }
                catch (AmazonDynamoDBException ex)
                {
                    Console.WriteLine($"[DynamoDB] ❌ DynamoDB error (attempt {attempt}): {ex.Message}");
                    if (attempt >= MaxAttempts) { Console.WriteLine(ex); throw; }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DynamoDB] ❌ Unexpected error (attempt {attempt}): {ex.Message}");
                    if (attempt >= MaxAttempts) { Console.WriteLine(ex); throw; }
                }

                // Exponential backoff: 500ms → 1s → 2s → 4s
                var delayMs = 500 * (int)Math.Pow(2, attempt - 1);
                Console.WriteLine($"[DynamoDB] Retrying in {delayMs}ms...");
                await Task.Delay(delayMs);
            }
        }
    }
}