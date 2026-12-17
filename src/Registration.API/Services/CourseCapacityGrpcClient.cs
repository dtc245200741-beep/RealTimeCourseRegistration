using Grpc.Net.Client;
using CourseCapacity.API;

namespace Registration.API.Services;

public class CourseCapacityGrpcClient
{
    private readonly CourseCapacityService.CourseCapacityServiceClient _client;

    public CourseCapacityGrpcClient(IConfiguration configuration)
    {
        var address = configuration["GrpcSettings:CourseCapacityUrl"]
            ?? "http://localhost:5103";

        var channel = GrpcChannel.ForAddress(address);
        _client = new CourseCapacityService.CourseCapacityServiceClient(channel);
    }

    public async Task<CapacityResponse> CheckCapacityAsync(int courseSectionId)
    {
        return await _client.CheckCapacityAsync(
            new CapacityRequest { CourseSectionId = courseSectionId });
    }

    public async Task<CapacityResponse> ReserveSeatAsync(int courseSectionId)
    {
        return await _client.ReserveSeatAsync(
            new CapacityRequest { CourseSectionId = courseSectionId });
    }

    public async Task<CapacityResponse> ReleaseSeatAsync(int courseSectionId)
    {
        return await _client.ReleaseSeatAsync(
            new CapacityRequest { CourseSectionId = courseSectionId });
    }
}