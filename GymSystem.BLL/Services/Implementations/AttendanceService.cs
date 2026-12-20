using GymSystem.BLL.Services.Interfaces;
using GymSystem.DAL.UnitOfWork.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Models.Entities;
using Microsoft.Extensions.Logging;

namespace GymSystem.BLL.Services.Implementations
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IUnitOfWork _uow;
        private readonly IRealtimeNotifier _realtimeNotifier;
        private readonly ILogger<AttendanceService> _logger;

        public AttendanceService(
            IUnitOfWork uow,
            IRealtimeNotifier realtimeNotifier,
            ILogger<AttendanceService> logger)
        {
            _uow = uow;
            _realtimeNotifier = realtimeNotifier;
            _logger = logger;
        }

        public async Task<IEnumerable<AttendanceRecordDto>> GetTodayAsync()
        {
            var records = await _uow.Attendance.GetTodayAsync();
            return records.Select(MapToDto);
        }

        public async Task<IEnumerable<AttendanceRecordDto>> GetByMemberAsync(int memberId)
        {
            var records = await _uow.Attendance.GetByMemberAsync(memberId);
            return records.Select(MapToDto);
        }

        public async Task<string> GetMemberNameAsync(int memberId)
        {
            var member = await _uow.Members.GetByIdAsync(memberId);
            return member?.FullName ?? "Unknown";
        }

        public async Task<IEnumerable<AttendanceRecordDto>> GetFilteredAsync(AttendanceFilterDto filter)
        {
            var records = await _uow.Attendance.GetFilteredAsync(filter.FromDate, filter.ToDate, filter.MemberId);
            return records.Select(MapToDto);
        }

        public async Task<CheckInDto> GetCheckInDataAsync()
        {
            var members = await _uow.Members.GetAllAsync();

            return new CheckInDto
            {
                Members = members.Select(m => new LookupItemDto
                {
                    Id = m.Id,
                    Name = m.FullName
                }).ToList()
            };
        }

        public async Task<CheckInResultDto> CheckInAsync(int memberId)
        {
            var member = await _uow.Members.GetByIdAsync(memberId);
            if (member == null)
            {
                _logger.LogWarning("Check-in failed: member {MemberId} not found", memberId);
                return new CheckInResultDto
                {
                    Success = false,
                    Message = "Member not found"
                };
            }

            var openCheckIn = await _uow.Attendance.GetOpenCheckInAsync(memberId);
            if (openCheckIn != null)
            {
                _logger.LogWarning(
                    "Check-in failed: member {MemberId} already checked in at {CheckInTime:HH:mm}",
                    memberId,
                    openCheckIn.CheckInTime);
                return new CheckInResultDto
                {
                    Success = false,
                    Message = $"Member already checked in at {openCheckIn.CheckInTime:hh:mm tt}"
                };
            }

            var activeSubscription = await _uow.Subscriptions.GetActiveSubscriptionAsync(memberId);
            if (activeSubscription == null || activeSubscription.EndDate.Date < DateTime.Today)
            {
                _logger.LogWarning(
                    "Check-in failed: member {MemberId} has no active subscription",
                    memberId);
                return new CheckInResultDto
                {
                    Success = false,
                    Message = "Member membership is not active"
                };
            }

            var record = new AttendanceRecord
            {
                MemberId = memberId,
                CheckInTime = DateTime.Now
            };

            await _uow.Attendance.AddAsync(record);
            await _uow.SaveChangesAsync();

            _logger.LogInformation(
                "Attendance check-in recorded: member {MemberId}, attendance {AttendanceId}",
                memberId,
                record.Id);

            await _realtimeNotifier.NotifyAttendanceChangedAsync(new AttendanceRealtimeEventDto
            {
                AttendanceId = record.Id,
                MemberId = memberId,
                MemberName = member.FullName,
                Timestamp = record.CheckInTime,
                IsCheckOut = false
            });

            return new CheckInResultDto
            {
                Success = true,
                Message = $"Check-in recorded for {member.FullName}"
            };
        }

        public async Task<CheckInResultDto> CheckOutAsync(int attendanceId)
        {
            var record = await _uow.Attendance.GetByIdAsync(attendanceId);

            if (record == null)
            {
                _logger.LogWarning(
                    "Check-out failed: attendance record {AttendanceId} not found",
                    attendanceId);
                return new CheckInResultDto
                {
                    Success = false,
                    Message = "Attendance record not found"
                };
            }

            if (record.CheckOutTime != null)
            {
                _logger.LogWarning(
                    "Check-out failed: attendance record {AttendanceId} already checked out at {CheckOutTime:HH:mm}",
                    attendanceId,
                    record.CheckOutTime);
                return new CheckInResultDto
                {
                    Success = false,
                    Message = $"Already checked out at {record.CheckOutTime:hh:mm tt}"
                };
            }

            record.CheckOutTime = DateTime.Now;
            _uow.Attendance.Update(record);
            await _uow.SaveChangesAsync();

            var duration = (record.CheckOutTime.Value - record.CheckInTime).TotalMinutes;

            _logger.LogInformation(
                "Attendance check-out recorded: member {MemberId}, attendance {AttendanceId}, duration {DurationMinutes:0.0} minutes",
                record.MemberId,
                attendanceId,
                duration);

            var member = await _uow.Members.GetByIdAsync(record.MemberId);

            await _realtimeNotifier.NotifyAttendanceChangedAsync(new AttendanceRealtimeEventDto
            {
                AttendanceId = record.Id,
                MemberId = record.MemberId,
                MemberName = member?.FullName ?? "Unknown",
                Timestamp = record.CheckOutTime.Value,
                IsCheckOut = true,
                DurationMinutes = duration
            });

            return new CheckInResultDto
            {
                Success = true,
                Message = $"Check-out recorded. Duration: {duration:F0} minutes"
            };
        }

        public Task<AttendanceStatsDto> GetStatsAsync(int? memberId = null)
            => _uow.Attendance.GetStatsAsync(memberId);

        private static AttendanceRecordDto MapToDto(AttendanceRecord entity) => new()
        {
            Id = entity.Id,
            MemberId = entity.MemberId,
            MemberName = entity.Member?.FullName ?? "Unknown",
            CheckInTime = entity.CheckInTime,
            CheckOutTime = entity.CheckOutTime
        };
    }
}
