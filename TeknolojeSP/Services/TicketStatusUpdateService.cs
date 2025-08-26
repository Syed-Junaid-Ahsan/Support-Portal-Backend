using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Identity.Client;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using TeknolojeSP.DTOs.TicketStatusUpdateDTO;
using TeknolojeSP.Enums;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using YamlDotNet.Core;

namespace TeknolojeSP.Services
{
    public interface ITicketStatusUpdateService
    {
        Task<(bool isSuccess, string message)> UpdateTicketAndTicketHistoryStatus(TicketStatusUpdateDTO dto);
        Task<(bool isSuccess, string message)> SendEmail(string TicketCode, string Project, string TicketDetails, string Email, string UserName, string ticketCreatedBy);
    }

    public class TicketStatusUpdateService : ITicketStatusUpdateService
    {
        private readonly ITicketStatusUpdateRepository _ticketStatusRepository;
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ITicketRepository _ticketRepository;
        private readonly IEmailService _emailService;

        public TicketStatusUpdateService(ITicketStatusUpdateRepository ticketRepository, AppDbContext appContext, IHttpContextAccessor httpContextAccessor, ITicketRepository ticketRepository1, IEmailService emailService)
        {
            _ticketStatusRepository = ticketRepository;
            _httpContextAccessor = httpContextAccessor;
            _context = appContext;
            _ticketRepository = ticketRepository1;
            _emailService = emailService;
        }

        public async Task<(bool isSuccess, string message)> UpdateTicketAndTicketHistoryStatus(TicketStatusUpdateDTO dto)
        {
            if (dto == null || dto.TicketId <= 0 || string.IsNullOrEmpty(dto.TicketStatus))
                return (false, "Invalid ticket status update request.");

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var ticket = await _ticketStatusRepository.GetTicketByIdAsync(dto.TicketId);
                if (ticket == null)
                    return (false, "Ticket not found.");

                if (ticket.Status == dto.TicketStatus)
                    return (false, $"Ticket is already in '{dto.TicketStatus}' status.");

                if (!Enum.TryParse<TicketStatus>(dto.TicketStatus, true, out var parsedStatus))
                    return (false, "Invalid ticket status.");

                if(dto.TicketStatus == "Open" || dto.TicketStatus == "Pending")
                    return (false, $"Ticket is already Opened.");

                if (ticket.Status == "Closed")
                    return (false, $"This Ticket is Closed Please Create New Ticket");        

                var userRoles = await _ticketStatusRepository.GetUserIdAndRoleByTicketIdAsync(dto.TicketId);

                var userIdStr = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;
               
                if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int loggedInUserId))
                    return (false, "User not logged in.");

                string LoginUserRoleName = await _ticketStatusRepository.GetRollNameByIdAsync(loggedInUserId);

                string CheckTicketStatus = await _ticketStatusRepository.GetTicketStatusByIdAsync(dto.TicketId);

                string fromUserName = await _ticketStatusRepository.GetFromUserNameByUserId(loggedInUserId);

                var existingHistories = await _ticketStatusRepository.GetAllTicketHistoryByIdAsync(dto.TicketId);

                (bool success, string message, List<TicketStatusUpdateSendEmailDto>? email) result;

                switch (parsedStatus)
                {
                    case TicketStatus.InProgress:
                        result = await HandleInProgressStatus(dto.TicketId, loggedInUserId, fromUserName, userRoles, existingHistories, CheckTicketStatus, LoginUserRoleName);
                        break;

                    case TicketStatus.SendToQA:
                        result = await HandleSendToQAStatus(dto.TicketId, loggedInUserId, fromUserName, userRoles, existingHistories, CheckTicketStatus, LoginUserRoleName);
                        break;

                    case TicketStatus.InQAReview:
                        result = await HandleInQAReviewStatus(dto.TicketId, loggedInUserId, fromUserName, userRoles, existingHistories, CheckTicketStatus, LoginUserRoleName);
                        break;

                    case TicketStatus.Fixed:
                        result = await HandleFixedStatus(dto.TicketId, loggedInUserId, fromUserName, userRoles, existingHistories, CheckTicketStatus, LoginUserRoleName);
                        break;

                    case TicketStatus.ReOpen:
                        result = await HandleReOpenStatus(dto.TicketId, loggedInUserId, fromUserName, userRoles, existingHistories, CheckTicketStatus, LoginUserRoleName);
                        break;

                    case TicketStatus.Closed:
                        result = await HandleClosedStatus(dto.TicketId, loggedInUserId, fromUserName, userRoles, existingHistories, LoginUserRoleName , LoginUserRoleName);
                        break;

                    default:
                        return (false, "Unsupported status.");
                }

                if (!result.success)
                {
                    await transaction.RollbackAsync();
                    return (false, result.message);
                }

                string ProjectName = await _ticketStatusRepository.GetProjectNameByIdAsync(dto.TicketId); 
                var tickets = await _ticketRepository.GetTicketByIdAsync(dto.TicketId);
                var ticketCreatedBy = $"{tickets.TicketSubmittedByNavigation?.FirstName ?? ""} {tickets.TicketSubmittedByNavigation?.LastName ?? ""}".Trim();

                ticket.Status = dto.TicketStatus;            
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                if (!result.email.IsNullOrEmpty())
                {
                    foreach (var Emaildata in result.email)
                    {
                        var User = userRoles.Where(x => x.UserId == Emaildata.ToUserId).FirstOrDefault();
                        await SendEmail(ticket.TicketCode, ProjectName, Emaildata.ActionDetail, User.Email, User.UserName, ticketCreatedBy);
                    }
                }

                return (true, "Ticket status updated and history recorded.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"Error occurred: {ex.Message}");
            }
        }

        private async Task<(bool success, string message, List<TicketStatusUpdateSendEmailDto>?)> HandleInProgressStatus(int ticketId, int fromUserId, string fromUserName, List<TicketStatusUpdateUserIdDTO> userRoles, List<TicketHistory> existingHistories, string ticketStatus, string RoleName)
        {

            if (RoleName != "DEVELOPER")
                return (false, "Only Developer can move tickets to InProgress status.",null);

            if (ticketStatus != "Open" && ticketStatus != "ReOpen")
                return (false, "Ticket must be in Open or ReOpen status to move to In Progress.",null);

            var developerHistories = existingHistories.Where(h => h.CurrentlyAtRole == "DEVELOPER" && h.IsActive).ToList();
            foreach (var history in developerHistories)
            {     
                if(history.ToUserId != history.FromUserId) 
                { 
                   history.IsActive = false;
                }
            }
            var developer = userRoles.FirstOrDefault(x => x.UserId == fromUserId);

            if (developer == null)
                return (false, "Developer not found for this ticket.",null);

            var objList = new List<TicketStatusUpdateSendEmailDto>();

            var (Action, actionDetail) = GenerateActionDetail(TicketStatus.InProgress, fromUserName, developer.UserName);

            await _context.TicketHistories.AddAsync(new TicketHistory
            {
                TicketId = ticketId,
                FromUserId = fromUserId,
                ToUserId = developer.UserId,
                CurentlyAt = developer.UserName,
                CurrentlyAtRole = "DEVELOPER",
                Action = Action,
                ActionDetail = actionDetail,
                ChangedDate = DateTimeOffset.UtcNow,
                IsActive = true
            });

            objList.Add(new TicketStatusUpdateSendEmailDto
            {
               ToUserId = developer.UserId,
               ActionDetail = actionDetail,
            });

            return (true, "Ticket moved to In Progress by the developer." , objList);
        }

        private async Task<(bool success, string message, List<TicketStatusUpdateSendEmailDto>?)> HandleSendToQAStatus(int ticketId, int fromUserId, string fromUserName, List<TicketStatusUpdateUserIdDTO> userRoles, List<TicketHistory> existingHistories, string ticketStatus, string RoleName)
        {
            if (RoleName != "DEVELOPER")
                return (false, "Only Developer can move tickets to SendToQA status.",null);

            if (ticketStatus != "InProgress")
                return (false, "Ticket must be in InProgress status to move to SendToQA.",null);

            var qaHistories = existingHistories.Where(h => h.CurrentlyAtRole == "QA" && h.IsActive).ToList();
            foreach (var history in qaHistories)
            {
                history.IsActive = false;
            }

            var qaUsers = userRoles.Where(x => x.RoleName == "QA").ToList();
          
            if (qaUsers == null || qaUsers.Count == 0)
                return (false, "Ticket could not be sent. No QA users are assigned to this project.",null);

            var objList = new List<TicketStatusUpdateSendEmailDto>();

            foreach (var qa in qaUsers)
            {
                var (Action, actionDetail) = GenerateActionDetail(TicketStatus.SendToQA, fromUserName, qa.UserName);
                await _context.TicketHistories.AddAsync(new TicketHistory
                {
                    TicketId = ticketId,
                    FromUserId = fromUserId,
                    ToUserId = qa.UserId,
                    CurentlyAt = qa.UserName,
                    CurrentlyAtRole = "QA",
                    Action = Action,
                    ActionDetail = actionDetail,
                    ChangedDate = DateTimeOffset.UtcNow,
                    IsActive = true
                });

                objList.Add(new TicketStatusUpdateSendEmailDto
                {
                    ToUserId = qa.UserId,
                    ActionDetail = actionDetail
                });
            }
            return (true, "Ticket successfully sent to QA.",objList);
        }

        private async Task<(bool success, string message, List<TicketStatusUpdateSendEmailDto>?)> HandleInQAReviewStatus(int ticketId, int fromUserId, string fromUserName, List<TicketStatusUpdateUserIdDTO> userRoles, List<TicketHistory> existingHistories, string ticketStatus, string RoleName)
        {
            if (RoleName != "QA")
                return (false, "Only QA can move tickets to InQAReview status.",null);

            if (ticketStatus != "SendToQA")
                return (false, "Ticket must be in SendToQA status to move to InQAReview.",null);

            var previousQAEntries = existingHistories.Where(h => h.CurrentlyAtRole == "QA" && h.IsActive).ToList();
            foreach (var history in previousQAEntries)
            {
                 history.IsActive = false;
            }
            var qaUser = userRoles.FirstOrDefault(x => x.UserId == fromUserId);

            var objList = new List<TicketStatusUpdateSendEmailDto>();

            if (qaUser != null)
            {
                var (Action, actionDetail) = GenerateActionDetail(TicketStatus.InQAReview, fromUserName, qaUser.UserName);
                await _context.TicketHistories.AddAsync(new TicketHistory
                {
                    TicketId = ticketId,
                    FromUserId = fromUserId,
                    ToUserId = qaUser.UserId,
                    CurentlyAt = qaUser.UserName,
                    CurrentlyAtRole = "QA",
                    Action = Action,
                    ActionDetail = actionDetail,
                    ChangedDate = DateTimeOffset.UtcNow,
                    IsActive = true
                });
                objList.Add(new TicketStatusUpdateSendEmailDto
                {
                    ToUserId = qaUser.UserId,
                    ActionDetail = actionDetail,
                });
                return (true, "Ticket is now under QA review.", objList);
            }
            return (false, "QA user not found or unauthorized.",null);
        }

        private async Task<(bool success, string message, List<TicketStatusUpdateSendEmailDto>?)> HandleFixedStatus(int ticketId, int fromUserId, string fromUserName, List<TicketStatusUpdateUserIdDTO> userRoles, List<TicketHistory> existingHistories, string ticketStatus, string RoleName)
        {

            if (RoleName == "DEVELOPER")
            {
                if (ticketStatus != "InProgress")
                    return (false, "Ticket must be in 'InProgress' status by Developer to move to 'Fixed'.",null);
            }
            else if (RoleName == "QA")
            {
                if (ticketStatus != "InQAReview")
                    return (false, "Ticket must be in 'InQAReview' status to move to 'Fixed'.",null);
            }
            else
            {
                return (false, "Only QA or Developer can move tickets to 'Fixed' status.",null);
            }

            var AllClient = userRoles.Where(x => x.RoleName == "CLIENT").ToList();

            var objList = new List<TicketStatusUpdateSendEmailDto>();

            if (AllClient != null)
            {
                foreach (var client in AllClient) 
                {     
                    var (Action, actionDetail) = GenerateActionDetail(TicketStatus.Fixed, fromUserName, client.UserName);
                    await _context.TicketHistories.AddAsync(new TicketHistory
                    {
                        TicketId = ticketId,
                        FromUserId = fromUserId,
                        ToUserId = client.UserId,
                        CurentlyAt = client.UserName,
                        CurrentlyAtRole = "CLIENT",
                        Action = Action,
                        ActionDetail = actionDetail,
                        ChangedDate = DateTimeOffset.UtcNow,
                        IsActive = true
                    });
                    objList.Add(new TicketStatusUpdateSendEmailDto
                    {
                        ToUserId = client.UserId,
                        ActionDetail = actionDetail
                    });
                }      
                return (true, "Ticket sent to client successfully.", objList);
            }
            return (false, "Client not found. Cannot assign ticket.",null);
        }

        private async Task<(bool success, string message, List<TicketStatusUpdateSendEmailDto>?)> HandleReOpenStatus( int ticketId, int fromUserId, string fromUserName, List<TicketStatusUpdateUserIdDTO> userRoles, List<TicketHistory> existingHistories, string ticketStatus, string RoleName)
        {       

            if (RoleName != "CLIENT" && RoleName != "QA")
                return (false, "Only Client or QA can move tickets to ReOpen status.",null);

            // Get current user's role (CLIENT or QA)
            string? currentUserRole = userRoles.FirstOrDefault(x => x.UserId == fromUserId)?.RoleName;

            if (string.IsNullOrEmpty(currentUserRole))
                return (false, "User role not found.",null);

            if (currentUserRole == "CLIENT")
            {
                foreach (var history in existingHistories)
                {
                    if (!(history.CurrentlyAtRole == "CLIENT" && history.FromUserId == history.ToUserId))
                         history.IsActive = false;
                }

                if (ticketStatus != "Fixed")
                    return (false, "Ticket must be in Fixed status to move to ReOpen.",null);

                var developers = userRoles.Where(x => x.RoleName == "DEVELOPER").ToList();
                if (developers.Count == 0)
                    return (false, "No developer found for reassigning.",null);

                var objList = new List<TicketStatusUpdateSendEmailDto>();

                foreach (var dev in developers)
                {
                    var (Action, actionDetail) = GenerateActionDetail(TicketStatus.ReOpen, fromUserName, dev.UserName);
                    await _context.TicketHistories.AddAsync(new TicketHistory
                    {
                        TicketId = ticketId,
                        FromUserId = fromUserId,
                        ToUserId = dev.UserId,
                        CurentlyAt = dev.UserName,
                        CurrentlyAtRole = dev.RoleName,
                        Action = Action,
                        ActionDetail = actionDetail,
                        ChangedDate = DateTimeOffset.UtcNow,
                        IsActive = true
                    });
                    objList.Add(new TicketStatusUpdateSendEmailDto
                    {
                        ToUserId = dev.UserId,
                        ActionDetail = actionDetail
                    });
                }
                return (true, "Ticket reopened and assigned to all developers.", objList);
            }
            else if (currentUserRole == "QA")
            {
                if (ticketStatus != "InQAReview")
                    return (false, "Ticket must be in InQAReview status to move to ReOpen.",null);

                var userIds = userRoles.Where(x => x.RoleName == "DEVELOPER").Select(x => x.UserId).ToList();

                var lastFixEntry = existingHistories
                                     .Where(x => userIds.Contains(x.ToUserId) && userIds.Contains(x.FromUserId) && x.CurrentlyAtRole == "DEVELOPER" && x.IsActive)
                                     .OrderByDescending(h => h.ChangedDate)
                                     .FirstOrDefault();

                var objList = new List<TicketStatusUpdateSendEmailDto>();

                if (lastFixEntry != null)
                {
                    var devUser = userRoles.FirstOrDefault(x => x.UserId == lastFixEntry.FromUserId);
                    if (devUser != null)
                    {
                        var (Action, actionDetail) = GenerateActionDetail(TicketStatus.ReOpen, fromUserName, devUser.UserName);
                        await _context.TicketHistories.AddAsync(new TicketHistory
                        {
                            TicketId = ticketId,
                            FromUserId = fromUserId,
                            ToUserId = devUser.UserId,
                            CurentlyAt = devUser.UserName,
                            CurrentlyAtRole = "DEVELOPER",
                            Action = Action,
                            ActionDetail = actionDetail,
                            ChangedDate = DateTimeOffset.UtcNow,
                            IsActive = true
                        });
                        objList.Add(new TicketStatusUpdateSendEmailDto
                        {
                            ToUserId = devUser.UserId,
                            ActionDetail = actionDetail
                        });
                        return (true, $"Ticket ReOpened and assigned back to developer {devUser.UserName}.",objList);
                    }

                    return (false, "Developer not found for reopening.",null);
                }

                return (false, "No history found to determine developer for reopen.",null);
            }

            return (false, "Unsupported role for reopening ticket.",null);
        }


        private async Task<(bool success, string message, List<TicketStatusUpdateSendEmailDto>?)> HandleClosedStatus(int ticketId, int fromUserId, string fromUserName, List<TicketStatusUpdateUserIdDTO> userRoles, List<TicketHistory> existingHistories, string RoleName, string ticketStatus)
        {
            if (RoleName != "CLIENT")
                return (false, "Only Client can move tickets to Closed status.",null);

            var ClientHistory = existingHistories.Where(u => u.FromUserId != u.ToUserId && u.CurrentlyAtRole == "CLIENT" && u.IsActive ==true ).ToList();
            if (ClientHistory != null) 
            {         
                foreach (var devHistory in ClientHistory) 
                {
                    if (devHistory.ToUserId != devHistory.FromUserId)
                    {               
                        devHistory.IsActive = false;
                    }
                }
            }

            var TicketCompletedByUsersId = existingHistories
                .Where(x => x.FromUserId == x.ToUserId && x.IsActive && x.CurrentlyAtRole == "DEVELOPER" || x.CurrentlyAtRole == "QA")
                .Select(x=>x.ToUserId).ToList();

            var clientUser = userRoles.FirstOrDefault(x => x.UserId == fromUserId && x.RoleName == "CLIENT");
            var objList = new List<TicketStatusUpdateSendEmailDto>();

            if (clientUser != null)
            {
                var (Action, actionDetail) = GenerateActionDetail(TicketStatus.Closed, fromUserName, clientUser.UserName);

                var ticketHistory = new TicketHistory
                {
                    TicketId = ticketId,
                    FromUserId = fromUserId,
                    ToUserId = clientUser.UserId,
                    CurentlyAt = clientUser.UserName,
                    CurrentlyAtRole = "CLIENT",
                    Action = Action,
                    ActionDetail = actionDetail,
                    ChangedDate = DateTimeOffset.UtcNow,
                    IsActive = false
                };

                objList.Add(new TicketStatusUpdateSendEmailDto
                {
                    ToUserId = clientUser.UserId,
                    ActionDetail = actionDetail
                });

                await _context.TicketHistories.AddAsync(ticketHistory);
                return (true, "Ticket closed and history updated.",objList);
            }

            return (false, "Client not found to assign closure.",null);
        }

        public static (string Action, string ActionDetail) GenerateActionDetail(TicketStatus status, string fromUser, string? toUser = null)
        {
            return status switch
            {
                TicketStatus.Open =>
                    ("Submitted", $"Ticket submitted by {fromUser}."),

                TicketStatus.Pending =>
                    ("Pending", $"The Ticket is currently pending with {fromUser}."),

                TicketStatus.InProgress =>
                    ("InProgress", $"Ticket is now in progress by {fromUser}." +
                        (toUser != null ? $" Assigned to {toUser}." : "")),

                TicketStatus.SendToQA =>
                    ("SendToQA", $"{fromUser} sent the ticket to QA team." +
                        (toUser != null ? $" Available for all QA members including {toUser}." : "")),

                TicketStatus.InQAReview =>
                    ("InQAReview", $"Ticket is under QA review by {fromUser}." +
                        (toUser != null ? $" QA responsible: {toUser}." : "")),

                TicketStatus.Fixed =>
                    ("Fixed", $"Ticket fixed by {fromUser} and sent to client." +
                        (toUser != null ? $" Waiting for confirmation from {toUser}." : "")),

                TicketStatus.ReOpen =>
                    ("ReOpened", $"Ticket ReOpened by {fromUser} and is now under review again." +
                        (toUser != null ? $" Forwarded to {toUser}." : "")),

                TicketStatus.Closed =>
                    ("Closed", $"Ticket closed by {fromUser}."),

                _ =>
                    ("Updated", $"{fromUser} changed status to {status}" +
                        (toUser != null ? $" for {toUser}." : ""))
            };

        }

        public async Task<(bool isSuccess, string message)> SendEmail(string TicketCode, string Project, string TicketDetails, string Email, string UserName, string ticketCreatedBy) 
        {
            if (!string.IsNullOrEmpty(Email))
            {
                var dynamicBody = $@"
                                  <p>Hello {UserName},</p>
                                  <p>{TicketDetails}</p>
                                  <p><strong>Ticket Code:</strong> {TicketCode}</p>
                                  <p><strong>Project Name:</strong> {Project}</p>
                                  <p><strong>Ticket Created By:</strong> {ticketCreatedBy}</p>";

                var result =  await _emailService.SendTemplatedEmailAsync(Email, "Ticket Assigned to You", dynamicBody);
                if(result.isSuccess == false)
                    return (result.isSuccess, result.message);
            }

            return (true, "Email sent successfully.");
        }
    }
}
