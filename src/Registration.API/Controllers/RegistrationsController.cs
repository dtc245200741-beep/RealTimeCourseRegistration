
using Registration.API.DTOs;
using Registration.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Registration.API.Data;
using Registration.API.Services;
using Registration.API.Events;

namespace Registration.API.Controllers
{
    [ApiController]
    [Route("students/{studentId:int}/registrations")]
    public class RegistrationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly CourseCapacityGrpcClient _grpcClient;
        private readonly RabbitMQPublisher _rabbitMQPublisher;

        public RegistrationsController(
            ApplicationDbContext context,
            CourseCapacityGrpcClient grpcClient,
            RabbitMQPublisher rabbitMQPublisher)
        {
            _context = context;
            _grpcClient = grpcClient;
            _rabbitMQPublisher = rabbitMQPublisher;
        }

        // GET: /students/1/registrations
        [HttpGet]
        public async Task<IActionResult> GetStudentRegistrations(int studentId)
        {
            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == studentId);

            if (!studentExists)
            {
                return NotFound(new
                {
                    message = "Không tìm thấy sinh viên."
                });
            }

            var registrations = await _context.CourseRegistrations
                .Where(r => r.StudentId == studentId)
                .Select(r => new
                {
                    r.Id,
                    r.StudentId,
                    r.CourseSectionId,
                    r.RegisteredAt,
                    Status = r.Status.ToString()
                })
                .ToListAsync();

            return Ok(registrations);
        }

        // GET: /students/1/registrations/check-capacity/1
        [HttpGet("check-capacity/{courseSectionId:int}")]
        public async Task<IActionResult> CheckCapacity(
            int studentId, int courseSectionId)
        {
            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == studentId);

            if (!studentExists)
            {
                return NotFound(new
                {
                    message = "Không tìm thấy sinh viên."
                });
            }

            try
            {
                var result = await _grpcClient.CheckCapacityAsync(
                    courseSectionId);

                return Ok(new
                {
                    result.Success,
                    result.RemainingSeats,
                    result.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(503, new
                {
                    message = "Không thể kết nối CourseCapacity API qua gRPC.",
                    detail = ex.Message
                });
            }
        }

        // POST: /registrations
        [HttpPost("/registrations")]
        public async Task<IActionResult> CreateRegistration(
            [FromBody] CreateRegistrationRequest request)
        {
            // 1. Kiểm tra sinh viên
            var studentExists = await _context.Students
                .AnyAsync(s => s.Id == request.StudentId);

            if (!studentExists)
            {
                return NotFound(new
                {
                    message = "Không tìm thấy sinh viên."
                });
            }

            // 2. Kiểm tra đăng ký trùng
            var duplicate = await _context.CourseRegistrations
                .AnyAsync(r =>
                    r.StudentId == request.StudentId &&
                    r.CourseSectionId == request.CourseSectionId &&
                    r.Status == RegistrationStatus.Registered);

            if (duplicate)
            {
                return Conflict(new
                {
                    message = "Sinh viên đã đăng ký lớp học phần này."
                });
            }

            var seatReserved = false;

            try
            {
                // 3. Gọi gRPC để giữ chỗ
                var reserveResult = await _grpcClient.ReserveSeatAsync(
                    request.CourseSectionId);

                if (!reserveResult.Success)
                {
                    return BadRequest(new
                    {
                        message = reserveResult.Message
                    });
                }

                seatReserved = true;

                // 4. Tạo bản ghi đăng ký
                var registration = new CourseRegistration
                {
                    StudentId = request.StudentId,
                    CourseSectionId = request.CourseSectionId,
                    RegisteredAt = DateTime.UtcNow,
                    Status = RegistrationStatus.Registered
                };

                _context.CourseRegistrations.Add(registration);
                await _context.SaveChangesAsync();

                // 5. Gửi sự kiện đăng ký thành công đến RabbitMQ
                await _rabbitMQPublisher.PublishRegistrationCreatedAsync(
                    new RegistrationCreatedEvent
                    {
                        RegistrationId = registration.Id,
                        StudentId = registration.StudentId,
                        CourseSectionId = registration.CourseSectionId,
                        RegisteredAt = registration.RegisteredAt
                    });

                return Ok(new
                {
                    message = "Đăng ký học phần thành công.",
                    registration.Id,
                    registration.StudentId,
                    registration.CourseSectionId,
                    registration.RegisteredAt,
                    Status = registration.Status.ToString(),
                    RemainingSeats = reserveResult.RemainingSeats
                });
            }
            catch (Exception ex)
            {
                // Không hoàn trả chỗ nếu dữ liệu đã được lưu thành công.
                // Tránh làm sai số lượng chỗ khi RabbitMQ gặp sự cố.
                if (seatReserved)
                {
                    var registrationSaved = await _context.CourseRegistrations
                        .AnyAsync(r =>
                            r.StudentId == request.StudentId &&
                            r.CourseSectionId == request.CourseSectionId &&
                            r.Status == RegistrationStatus.Registered);

                    if (!registrationSaved)
                    {
                        try
                        {
                            await _grpcClient.ReleaseSeatAsync(
                                request.CourseSectionId);
                        }
                        catch (Exception releaseEx)
                        {
                            // Ghi nhận lỗi hoàn trả chỗ để xử lý sau.
                        }
                    }
                }

                return StatusCode(503, new
                {
                    message = "Có lỗi xảy ra khi xử lý đăng ký học phần.",
                    detail = ex.Message
                });
            }
        }

        // DELETE: /students/1/registrations/1
        [HttpDelete("{registrationId:int}")]
        public async Task<IActionResult> CancelRegistration(
            int studentId, int registrationId)
        {
            // 1. Tìm đăng ký thuộc về sinh viên
            var registration = await _context.CourseRegistrations
                .FirstOrDefaultAsync(r =>
                    r.Id == registrationId &&
                    r.StudentId == studentId);

            if (registration == null)
            {
                return NotFound(new
                {
                    message = "Không tìm thấy đăng ký học phần."
                });
            }

            // 2. Kiểm tra trạng thái đăng ký
            if (registration.Status == RegistrationStatus.Cancelled)
            {
                return BadRequest(new
                {
                    message = "Đăng ký này đã được hủy trước đó."
                });
            }

            try
            {
                // 3. Gọi gRPC để giải phóng chỗ
                var releaseResult = await _grpcClient.ReleaseSeatAsync(
                    registration.CourseSectionId);

                if (!releaseResult.Success)
                {
                    return BadRequest(new
                    {
                        message = releaseResult.Message
                    });
                }

                // 4. Cập nhật trạng thái đăng ký
                registration.Status = RegistrationStatus.Cancelled;

                await _context.SaveChangesAsync();

                // 5. Gửi sự kiện hủy đăng ký đến RabbitMQ
                await _rabbitMQPublisher.PublishRegistrationCancelledAsync(
                    new RegistrationCancelledEvent
                    {
                        RegistrationId = registration.Id,
                        StudentId = registration.StudentId,
                        CourseSectionId = registration.CourseSectionId,
                        CancelledAt = DateTime.UtcNow
                    });

                return Ok(new
                {
                    message = "Hủy đăng ký học phần thành công.",
                    registration.Id,
                    registration.StudentId,
                    registration.CourseSectionId,
                    Status = registration.Status.ToString(),
                    RemainingSeats = releaseResult.RemainingSeats
                });
            }
            catch (Exception ex)
            {
                return StatusCode(503, new
                {
                    message = "Có lỗi xảy ra khi hủy đăng ký học phần.",
                    detail = ex.Message
                });
            }
        }
    }
}
