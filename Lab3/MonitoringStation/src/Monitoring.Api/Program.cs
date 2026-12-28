using Monitoring.Api.Features.Auth;
using Monitoring.Api.Configuration;
using Monitoring.Api.Features.Stations;
using Monitoring.Api.Features.Users;
using Monitoring.Api.Features.Inspections;
using Monitoring.Api.Features.Defects;
using Monitoring.Api.Features.Devices;
using Monitoring.Api.Features.DeviceProfiles;
using Monitoring.Api.Features.DeviceAssignments;
using Monitoring.Api.Features.Telemetry;
using Monitoring.Api.Features.Readiness;
using Monitoring.Api.Features.Admission;
using Monitoring.Api.Features.Audit;
using Monitoring.Api.Features.ComponentTypes;
using Monitoring.Api.Features.StationComponents;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseKestrel(options =>
{
    var port = builder.Configuration.GetValue<int?>("ApiPort") ?? 5187;
    if (builder.Configuration.GetValue<bool>("ApiListenAny"))
    {
        options.ListenAnyIP(port);
    }
    else
    {
        options.ListenLocalhost(port);
    }
});

builder.Services.AddProblemDetails();

builder.ConfigureDatabase();
builder.ConfigureAuthentication();
builder.ConfigureSwagger();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.EnableSwagger();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapStationEndpoints();
app.MapComponentTypeEndpoints();
app.MapStationComponentEndpoints();
app.MapUserEndpoints();
app.MapInspectionEndpoints();
app.MapDefectEndpoints();
app.MapDeviceEndpoints();
app.MapDeviceProfileEndpoints();
app.MapDeviceAssignmentEndpoints();
app.MapTelemetryEndpoints();
app.MapReadinessEndpoints();
app.MapAdmissionEndpoints();
app.MapAuditEndpoints();

await app.InitializeDatabaseAsync();
await app.InitializeAdministratorAsync();

await app.RunAsync();

