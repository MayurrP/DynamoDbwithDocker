using Amazon.DynamoDBv2;
using RegionpocApi.Infrastructure;
using RegionpocApi.RegionpocApi.Infrastructure;
using RegionpocApi.Settings;

var builder = WebApplication.CreateBuilder(args);

// -------------------------------------------------------
// 1. Bind settings from appsettings.json
// -------------------------------------------------------
var dynamoDbSettings = builder.Configuration
    .GetSection("DynamoDb").Get<DynamoDbSettings>()!;

var awsSettings = builder.Configuration
    .GetSection("AWS").Get<AwsSettings>()!;

builder.Services.Configure<DynamoDbSettings>(
    builder.Configuration.GetSection("DynamoDb"));

// -------------------------------------------------------
// 2. Register DynamoDB client + Repository (see DynamoDbServiceExtensions.cs)
// -------------------------------------------------------
builder.Services.AddDynamoDb(dynamoDbSettings, awsSettings);

// -------------------------------------------------------
// 3. Add Controllers + Swagger
// -------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// -------------------------------------------------------
// 4. Auto-create the DynamoDB table on startup (see DynamoDbInitializer.cs)
// -------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var dynamoDb = scope.ServiceProvider.GetRequiredService<IAmazonDynamoDB>();
    await DynamoDbInitializer.EnsureTableExistsAsync(dynamoDb, dynamoDbSettings);
}

// -------------------------------------------------------
// 5. HTTP Pipeline
// -------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
