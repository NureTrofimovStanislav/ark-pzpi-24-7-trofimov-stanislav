namespace Monitoring.Api.Features.StationComponents;

public sealed record StationComponentResponse(long StationId, long ComponentTypeId, int RequiredQuantity, int ActualQuantity);
