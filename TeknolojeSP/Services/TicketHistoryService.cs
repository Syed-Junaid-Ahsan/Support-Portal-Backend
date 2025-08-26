using Microsoft.AspNetCore.Components.Routing;
using System.Net.Sockets;
using TeknolojeSP.DTOs.TicketHistoryDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{
    public interface ITicketHistoryService
    {
        Task<(bool IsSuccess, string message)> CreateTicketHistory(int projectId, int TicketId, int ticketSubmittedBy);

        Task<TicketHistoryDetailsDTO> TicketHistoryDetail(int Ticketid);

        Task<List<TicketHistoryDetailTimeLineDTO>> GetTicketHistoryTimeLine(int ticketId);

        Task<TicketFullDetailDTO> GetFullTicketDetailsAsync(int ticketId);
    }
    public class TicketHistoryService : ITicketHistoryService
    {
        private readonly ITicketHistoryRepository _ticketHistoryRepository;
        private readonly ICommentService _commentService;
        private readonly ITicketRepository _ticketRepository;
        private readonly ITicketStatusUpdateService _ticketStatusUpdateService;

        public TicketHistoryService(ITicketHistoryRepository ticketHistoryRepository, ICommentService commentService, ITicketRepository ticketRepository, ITicketStatusUpdateService ticketStatusUpdateService)
        {
            _ticketHistoryRepository = ticketHistoryRepository;
            _commentService = commentService;
            _ticketRepository = ticketRepository;
            _ticketStatusUpdateService = ticketStatusUpdateService;
        }

        public async Task<(bool IsSuccess, string message)> CreateTicketHistory(int projectId, int TicketId, int ticketSubmittedBy) 
        {
            var RoleIdAndName = await _ticketHistoryRepository.GetRoleByProject(projectId);
            if (RoleIdAndName == null || !RoleIdAndName.Any())
                return (false, "No roles found for the specified project.");

            var ClientIdAndName = await _ticketHistoryRepository.GetClientByProject(projectId);   

            var ClientUserNameRoleName = await _ticketHistoryRepository.GetUserNameAndRoleNameById(ticketSubmittedBy);
            if (string.IsNullOrEmpty(ClientUserNameRoleName.UserName) || string.IsNullOrEmpty(ClientUserNameRoleName.RoleName))
                return (false, "User or role information is missing.");

            var rolesNormalized = RoleIdAndName
                                 .Select(r => r.RoleName.Trim().ToLower())
                                 .ToList();

            bool hasDeveloper = rolesNormalized.Contains("developer");

            if (!hasDeveloper)
                return (false, "Developer role not found in this project.");

           List<int> ResourceOwnerId = await _ticketRepository.GetResourceOwnerByTicketIdAsync(TicketId);

            var developers = RoleIdAndName
                .Where(r => r.RoleName.Trim().ToLower() == "developer")
                .ToList();

            foreach (int ownerId in ResourceOwnerId)
            {
                bool isOwnerIncluded = developers.Any(r => r.UserId == ownerId);

                if (!isOwnerIncluded)
                {
                    var resourceOwner = RoleIdAndName
                        .FirstOrDefault(r => r.UserId == ownerId && r.RoleName != "CLIENT");

                    if (resourceOwner != null)
                    {
                        developers.Add(resourceOwner);
                    }
                }
            }

            if (!developers.Any())
            return (false, "No developers found in this project.");

            List<TicketHistory> historyList = new List<TicketHistory>();

            historyList.Add(new TicketHistory
            {
                TicketId = TicketId,
                FromUserId = ticketSubmittedBy,
                ToUserId = ticketSubmittedBy,
                CurentlyAt = ClientUserNameRoleName.UserName,
                CurrentlyAtRole = ClientUserNameRoleName.RoleName,
                ChangedDate = DateTimeOffset.UtcNow,
                Action = "Submitted",
                ActionDetail = $"Ticket submitted By {ClientUserNameRoleName.UserName}.",
                IsActive = true
            });

            foreach (var client in ClientIdAndName.Where(c => c.UserId != ticketSubmittedBy))
            {
                historyList.Add(new TicketHistory
                {
                    TicketId = TicketId,
                    FromUserId = client.UserId,
                    ToUserId = client.UserId,
                    CurentlyAt = client.UserName,
                    CurrentlyAtRole = client.RoleName,
                    ChangedDate = DateTimeOffset.UtcNow,
                    Action = "Ticket Created",
                    ActionDetail = $"Ticket submitted by {ClientUserNameRoleName.UserName}.",
                    IsActive = true
                });
            }

            foreach (var role in developers)
            {
                historyList.Add(new TicketHistory
                {
                    TicketId = TicketId,
                    FromUserId = ticketSubmittedBy,
                    ToUserId = role.UserId,
                    CurentlyAt = role.UserName,
                    CurrentlyAtRole = role.RoleName,
                    Action = "Pending",
                    ActionDetail = $"Ticket is pending for review by {role.UserName}.",
                    ChangedDate = DateTimeOffset.UtcNow,
                    IsActive = true
                });
            }

            await _ticketHistoryRepository.CreateTicketHistoryAsync(historyList);

            var ticket = await _ticketRepository.GetTicketByIdAsync(TicketId);
            var ticketCode = ticket.TicketCode;
            var ticketProject = ticket.Project.Name;
            var ticketCreatedBy = $"{ticket.TicketSubmittedByNavigation.FirstName} {ticket.TicketSubmittedByNavigation.LastName}";
            string ActionDetail = "Ticket Assigned to you";
            foreach (var user in developers)
            {
                if (!string.IsNullOrEmpty(user.Email))
                {
                    _ticketStatusUpdateService.SendEmail(ticketCode, ticketProject, ActionDetail, user.Email, user.UserName, ticketCreatedBy);
                }
            }

            return (true, "Ticket history created successfully.");
        }

        //-------------------------Ticket History Timeline-------------------------//

        public async Task<TicketHistoryDetailsDTO> TicketHistoryDetail(int ticketId)
        {
            var (submittedBy, submittedDate, lastUpdated) = await _ticketHistoryRepository.GetTicketHistoryDetailAsync(ticketId);

            return new TicketHistoryDetailsDTO
            {
                SubmittedBy = submittedBy,
                SubmittedDate = submittedDate,
                LastUpdated = lastUpdated
            };
        }

        public async Task<List<TicketHistoryDetailTimeLineDTO>> GetTicketHistoryTimeLine(int ticketId)
        {
            return await _ticketHistoryRepository.GetTicketHistoryTimelLineAsync(ticketId);
        }

        public async Task<TicketFullDetailDTO> GetFullTicketDetailsAsync(int ticketId)
        {
            var ticketDetails = await TicketHistoryDetail(ticketId);
            var timeline = await GetTicketHistoryTimeLine(ticketId);
            var comments = await _commentService.GetAllComments(ticketId);

            return new TicketFullDetailDTO
            {
                TicketDetails = ticketDetails,
                TicketHistoryTimeline = timeline,
                Comments = comments
            };
        }
    }
}
