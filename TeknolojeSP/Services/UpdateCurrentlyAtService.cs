using System;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TeknolojeSP.DTOs.TicketDTO;
using TeknolojeSP.DTOs.TicketStatusUpdateDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using YamlDotNet.Core;

namespace TeknolojeSP.Services
{
    public interface IUpdateCurrentlyAtService
    {
        Task<(bool isSuccess, string message)> UpdateTicketCurrentlyAt(TicketCurrentlyAtUpdateDTO dto);
    }

    public class UpdateCurrentlyAtService : IUpdateCurrentlyAtService
    {
        private readonly IUpdateCurrentlyAtRepository _updateCurrentlyAtRepository;
        private readonly ITicketStatusUpdateRepository _ticketStatusRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AppDbContext _context;
        private readonly ITicketRepository _ticketRepository;

        public UpdateCurrentlyAtService(IUpdateCurrentlyAtRepository updateCurrentlyAtRepository, ITicketStatusUpdateRepository ticketStatusUpdateRepository, IHttpContextAccessor httpContextAccessor, AppDbContext context, ITicketRepository ticketRepository) 
        {
            _updateCurrentlyAtRepository = updateCurrentlyAtRepository;
            _ticketStatusRepository = ticketStatusUpdateRepository;
            _httpContextAccessor = httpContextAccessor;
            _context = context;
            _ticketRepository = ticketRepository;
        }

        public async Task<(bool isSuccess, string message)> UpdateTicketCurrentlyAt(TicketCurrentlyAtUpdateDTO dto)
        {
            if (dto == null || dto.TicketId <= 0 || dto.UserId <= 0)
                return (false, "Invalid ticket Id or User Id.");

            var ticket = await _ticketStatusRepository.GetTicketByIdAsync(dto.TicketId);
            if (ticket == null)
                return (false, "Ticket not found.");

            var existingHistories = await _updateCurrentlyAtRepository.GetAllTicketHistoryByIdAsync(dto.TicketId);

            var userIdStr = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int loggedInUserId))
                return (false, "User not logged in.");

            string fromUserName = await _ticketStatusRepository.GetFromUserNameByUserId(loggedInUserId);
            var toUser = await _updateCurrentlyAtRepository.GetuserNameAndRollByIdAsync(dto.UserId);

            var (success, message) = await AssignTicketAsync(dto.TicketId, loggedInUserId, fromUserName, existingHistories, toUser, ticket);

            return (success, message);
        }


        private async Task<(bool isSuccess, string message)> AssignTicketAsync(
        int ticketId,
        int fromUserId,
        string fromUserName,
        List<TicketHistory> existingHistories,
        TicketStatusUpdateUserIdDTO toUser,
        Ticket ticket)
        {
            if (toUser == null || string.IsNullOrWhiteSpace(toUser.RoleName))
                return (false, "Target user information is missing.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var roleToDeactivate = toUser.RoleName.ToUpperInvariant();

                var historyToDeactivate = existingHistories
                     .Where(x => x.CurrentlyAtRole == roleToDeactivate)
                     .ToList();

                bool anyToDeactivate = historyToDeactivate.Any();

               //int ResourceOwnerId = await _ticketRepository.GetResourceOwnerByTicketIdAsync(ticketId);

                if (anyToDeactivate)
                {
                    foreach (var row in historyToDeactivate)
                    {
                        if (!(row.CurrentlyAtRole == "CLIENT" && row.ToUserId == row.FromUserId))
                        {
                            row.IsActive = false;
                        }
                    }
                }

                var action = roleToDeactivate switch
                {
                    "DEVELOPER" => "InProgress",
                    "QA" => "InQAReview",
                    "CLIENT" => "Fixed",
                    _ => "Reassign"
                };

                var actionDetail = action switch
                {
                    "InProgress" => $"Ticket is now in progress by {fromUserName}. Assigned to {toUser.UserName}.",
                    "InQAReview" => $"Ticket is under QA review by {fromUserName}. QA responsible: {toUser.UserName}.",
                    "Fixed" => $"Ticket fixed by {fromUserName}. and sent to client: {toUser.UserName}. Waiting for confirmation from {toUser.UserName}.",
                    _ => $"Ticket reassigned by {fromUserName} to {toUser.UserName}."
                };

                var now = DateTimeOffset.UtcNow;

                if (toUser.RoleName == "DEVELOPER" || toUser.RoleName == "QA")
                {
                    await _context.TicketHistories.AddAsync(new TicketHistory
                    {
                        TicketId = ticketId,
                        FromUserId = fromUserId,
                        ToUserId = toUser.UserId,
                        CurentlyAt = toUser.UserName,
                        CurrentlyAtRole = toUser.RoleName,
                        Action = "ReAssign",
                        ActionDetail = $"Ticket reassigned by {fromUserName} to {toUser.UserName}.",
                        ChangedDate = now,
                        IsActive = false
                    });

                    await _context.TicketHistories.AddAsync(new TicketHistory
                    {
                        TicketId = ticketId,
                        FromUserId = toUser.UserId,
                        ToUserId = toUser.UserId,
                        CurentlyAt = toUser.UserName,
                        CurrentlyAtRole = toUser.RoleName,
                        Action = action,
                        ActionDetail = actionDetail,
                        ChangedDate = now,
                        IsActive = true
                    });
                }
                else if (toUser.RoleName == "CLIENT") 
                {
                    await _context.TicketHistories.AddAsync(new TicketHistory
                    {
                        TicketId = ticketId,
                        FromUserId = fromUserId,
                        ToUserId = toUser.UserId,
                        CurentlyAt = toUser.UserName,
                        CurrentlyAtRole = toUser.RoleName,
                        Action = action,
                        ActionDetail = actionDetail,
                        ChangedDate = now,
                        IsActive = true
                    });

                }
                ticket.Status = action;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, $"Ticket successfully reassigned to {toUser.UserName}.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, "Failed to Update ticket.");
            }
        }
    }
}
