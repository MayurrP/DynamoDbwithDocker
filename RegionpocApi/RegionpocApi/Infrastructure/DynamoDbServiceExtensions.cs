using Amazon;
using Amazon.DynamoDBv2;
using Amazon.Runtime;
using RegionpocApi.Repositories;
using RegionpocApi.Settings;

namespace RegionpocApi.RegionpocApi.Infrastructure
{
    // Extension methods on IServiceCollection to register all DynamoDB-related services
    public static class DynamoDbServiceExtensions
    {
        // Call this from Program.cs to register the DynamoDB client and repository
        public static IServiceCollection AddDynamoDb(
            this IServiceCollection services,
            DynamoDbSettings dynamoDbSettings,
            AwsSettings awsSettings)
        {
            // Register the DynamoDB client as a singleton
            services.AddSingleton<IAmazonDynamoDB>(_ =>
                BuildDynamoDbClient(dynamoDbSettings, awsSettings));

            // Register the repository using the repository pattern
            services.AddScoped<IRegionRepository, RegionRepository>();

            return services;
        }

        // -------------------------------------------------------
        // Builds the correct client based on UseLocal flag
        // -------------------------------------------------------
        private static IAmazonDynamoDB BuildDynamoDbClient(
            DynamoDbSettings dynamoDbSettings,
            AwsSettings awsSettings)
        {
            if (dynamoDbSettings.UseLocal)
            {
                // Local Docker DynamoDB – dummy credentials, no real AWS auth needed
                var config = new AmazonDynamoDBConfig
                {
                    ServiceURL = dynamoDbSettings.ServiceUrl,   // e.g. http://localhost:8000
                    UseHttp    = true
                };

                var credentials = new BasicAWSCredentials("local", "local");

                Console.WriteLine($"[DynamoDB] Connecting to local Docker: {dynamoDbSettings.ServiceUrl}");
                return new AmazonDynamoDBClient(credentials, config);
            }
            else
            {
                // Real AWS DynamoDB – explicit IAM credentials from appsettings.json
                var config = new AmazonDynamoDBConfig
                {
                    RegionEndpoint = RegionEndpoint.GetBySystemName(awsSettings.Region)
                };

                var credentials = new BasicAWSCredentials(awsSettings.AccessKey, awsSettings.SecretKey);

                Console.WriteLine($"[DynamoDB] Connecting to AWS region: {awsSettings.Region}");
                return new AmazonDynamoDBClient(credentials, config);
            }
        }
    }
}
