namespace RegionpocApi.Settings
{
    // Holds AWS credentials and region loaded from the "AWS" section in appsettings.json
    public class AwsSettings
    {
        // AWS region e.g. "ap-south-1"
        public string Region { get; set; } = string.Empty;

        // IAM access key ID
        public string AccessKey { get; set; } = string.Empty;

        // IAM secret access key
        public string SecretKey { get; set; } = string.Empty;
    }
}
