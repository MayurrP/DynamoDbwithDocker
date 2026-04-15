namespace RegionpocApi.Settings
{
    // Holds DynamoDB connection settings loaded from appsettings.json
    public class DynamoDbSettings
    {
        // When true, connects to local Docker DynamoDB; when false, targets real AWS DynamoDB
        public bool UseLocal { get; set; } = true;

        // The local DynamoDB URL when running via Docker e.g. http://localhost:8000
        public string ServiceUrl { get; set; } = string.Empty;

        // DynamoDB table name for regions
        public string TableName { get; set; } = string.Empty;
    }
}
