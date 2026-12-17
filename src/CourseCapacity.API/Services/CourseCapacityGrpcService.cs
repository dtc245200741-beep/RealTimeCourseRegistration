
using CourseCapacity.API.Data;
using CourseCapacity.API;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;

namespace CourseCapacity.API.Services;

public class CourseCapacityGrpcService : CourseCapacityService.CourseCapacityServiceBase
{
    private readonly ApplicationDbContext _context;

    public CourseCapacityGrpcService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Kiểm tra số chỗ còn lại
    public override async Task<CapacityResponse> CheckCapacity(
        CapacityRequest request,
        ServerCallContext context)
    {
        var course = await _context.CourseSections
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CourseSectionId);

        if (course == null)
        {
            return new CapacityResponse
            {
                Success = false,
                RemainingSeats = 0,
                Message = "Không tìm thấy lớp học phần."
            };
        }

        return new CapacityResponse
        {
            Success = course.RemainingSeats > 0,
            RemainingSeats = course.RemainingSeats,
            Message = course.RemainingSeats > 0
                ? "Lớp học phần còn chỗ."
                : "Lớp học phần đã đầy."
        };
    }

    // Giữ chỗ khi đăng ký
    public override async Task<CapacityResponse> ReserveSeat(
        CapacityRequest request,
        ServerCallContext context)
    {
        var updated = await _context.CourseSections
            .Where(c => c.Id == request.CourseSectionId
                        && c.RegisteredCount < c.Capacity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.RegisteredCount, c => c.RegisteredCount + 1));

        if (updated == 0)
        {
            var course = await _context.CourseSections
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CourseSectionId);

            return new CapacityResponse
            {
                Success = false,
                RemainingSeats = course?.RemainingSeats ?? 0,
                Message = course == null
                    ? "Không tìm thấy lớp học phần."
                    : "Lớp học phần đã đầy."
            };
        }

        var remaining = await _context.CourseSections
            .Where(c => c.Id == request.CourseSectionId)
            .Select(c => c.Capacity - c.RegisteredCount)
            .SingleAsync();

        return new CapacityResponse
        {
            Success = true,
            RemainingSeats = remaining,
            Message = "Giữ chỗ thành công."
        };
    }

    // Giải phóng chỗ khi hủy đăng ký
    public override async Task<CapacityResponse> ReleaseSeat(
        CapacityRequest request,
        ServerCallContext context)
    {
        var updated = await _context.CourseSections
            .Where(c => c.Id == request.CourseSectionId
                        && c.RegisteredCount > 0)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.RegisteredCount, c => c.RegisteredCount - 1));

        if (updated == 0)
        {
            var course = await _context.CourseSections
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.CourseSectionId);

            return new CapacityResponse
            {
                Success = false,
                RemainingSeats = course?.RemainingSeats ?? 0,
                Message = course == null
                    ? "Không tìm thấy lớp học phần."
                    : "Số lượng đăng ký hiện tại bằng 0."
            };
        }

        var remaining = await _context.CourseSections
            .Where(c => c.Id == request.CourseSectionId)
            .Select(c => c.Capacity - c.RegisteredCount)
            .SingleAsync();

        return new CapacityResponse
        {
            Success = true,
            RemainingSeats = remaining,
            Message = "Giải phóng chỗ thành công."
        };
    }
}
