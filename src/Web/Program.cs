using FTI.SQMS.Web.Configurations;
using FTI.SQMS.Web.Extensions;
using FTI.SQMS.Web.Infrastructures.Auditing;
using FTI.SQMS.Web.Infrastructures.Documents;
using FTI.SQMS.Web.Infrastructures.FeatureFlags;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.Infrastructures.Mqtt;
using FTI.SQMS.Web.Infrastructures.Observability;
using FTI.SQMS.Web.Infrastructures.Outbox;
using FTI.SQMS.Web.Infrastructures.Persistance;
using FTI.SQMS.Web.Infrastructures.Storage;
using FTI.SQMS.Web.Modules.Analytics;
using FTI.SQMS.Web.Modules.Departments;
using FTI.SQMS.Web.Modules.Devices;
using FTI.SQMS.Web.Modules.Queues;
using FTI.SQMS.Web.Modules.Queues.Endpoints;
using FTI.SQMS.Web.Modules.Queues.Hubs;

//========== Begin Application Bootstrap ==========//
var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;
var configuration = builder.Configuration;
var environment = builder.Environment;

// Global options binding and validation
services.AddOptions<ApplicationOptions>()
    .Bind(configuration.GetSection(ApplicationOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Framework service collection
services.AddWebServices(configuration, environment);

// Infrastructure service collection
services.AddPersistance(configuration)
    .AddStorage(configuration)
    .AddDocumentService(configuration)
    .AddObservability(configuration)
    .AddIdentityInfrastructure(configuration, environment)
    .AddAuditingInfrastructure()
    .AddOutboxInfrastructure(configuration)
    .AddFeatureFlags()
    .AddMqttInfrastructure(configuration)
    .AddMachineLearningInfrastructure();

// Modules service collection
services.AddDepartmentsModule()
    .AddDevicesModule()
    .AddQueuesModule()
    .AddAnalyticsModule();

services.AddSignalR();

//========== End Application Bootstrap ==========//

var app = builder.Build();

//========== Begin Request Pipeline ==========//
app.UseWebApplication();
app.MapWebEndpoints();
app.MapHub<QueueHub>("/hubs/queue");
app.MapIoTQueueEndpoints();
//========== End Request Pipeline ==========//

await app.InitializeDevelopmentDataAsync();

app.Run();