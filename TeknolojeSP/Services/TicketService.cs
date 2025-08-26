using System.Net.Mail;
using System.Net.Sockets;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeknolojeSP.DTOs.TciketDetailDTO;
using TeknolojeSP.DTOs.TicketDTO;
using TeknolojeSP.Enums;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using YamlDotNet.Serialization;

namespace TeknolojeSP.Services
{
    public interface ITicketService
    {
        Task<List<TicketReadDTO>> GetAllTickets();
        Task<List<AttachmentDto>> GetAttachmentsByIdsAsync(List<int> ids);
        Task<(bool IsSuccess, string message)> CreateTicket(CreateAndUpdateTicketDTO ticket);
        Task<TicketReadByIdDTO> GetTicketById(int id);
        Task<(bool isSuccess, string message)> UpdateTicket(TicketUpdateDTO dto);
        Task<(bool isSuccess, string message)> DeleteAttachmentsByIds(List<int> ids);
        Task<(bool isSuccess, string message)> DeleteTicketById(int id);
        Task<CreateTicketDetailDto> GetCreateTicketDetailDtos();
    }

    public class TicketService : ITicketService
    {
        private readonly ITicketRepository _ticketRepository;
        IWebHostEnvironment _env;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AppDbContext _context;
        private readonly ITicketHistoryService _ticketHistoryService;
        private readonly ITicketStatusUpdateRepository _ticketStatusUpdateRepository;
        private readonly IConfiguration _configuration;

        public TicketService(ITicketRepository ticketRepository, IWebHostEnvironment webHostEnvironment, IHttpContextAccessor httpContextAccessor, AppDbContext appContext, ITicketHistoryService ticketHistoryService, ITicketStatusUpdateRepository ticketStatusUpdateRepository, IConfiguration configuration)
        {
            _ticketRepository = ticketRepository;
            _env = webHostEnvironment;
            _httpContextAccessor = httpContextAccessor;
            _context = appContext;
            _ticketHistoryService = ticketHistoryService;
            _ticketStatusUpdateRepository = ticketStatusUpdateRepository;
            _configuration = configuration;
        }

        public async Task<List<TicketReadDTO>> GetAllTickets()
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;

           //  var FilePath = _configuration["StaticPaths:TicketAttachments"];
            var frontEndUrl = _configuration["EmailSettings:Front-end"];
            if (string.IsNullOrEmpty(userId))
                return null;

            int ticketSubmittedBy = 0;
            if (int.TryParse(userId, out int parsedId))
            {
                ticketSubmittedBy = parsedId;
            }

            var rows = await _ticketRepository.GetAllTicketAsync(parsedId);

            return rows.Select(ticket =>
            {
                 List<string> currentlyAtList = new();

                if (ticket.TicketHistories != null)
                {
                    if (ticket.Status == "Open" || ticket.Status == "ReOpen")
                    {
                        currentlyAtList = ticket.TicketHistories
                            .Where(x => x.IsActive && x.CurrentlyAtRole == "DEVELOPER" && x.FromUserId != x.ToUserId)
                            .GroupBy(x => x.ToUserId)
                            .Select(g => g.First().CurentlyAt)
                            .ToList();
                    }
                    else if (ticket.Status == "InProgress")
                    {
                        currentlyAtList = ticket.TicketHistories
                            .Where(x => x.IsActive && x.CurrentlyAtRole == "DEVELOPER" && x.FromUserId == x.ToUserId)
                            .GroupBy(x => x.ToUserId)
                            .Select(g => g.First().CurentlyAt)
                            .ToList();
                    }
                    else if (ticket.Status == "SendToQA")
                    {
                        currentlyAtList = ticket.TicketHistories
                            .Where(x => x.IsActive && x.CurrentlyAtRole == "QA" && x.FromUserId != x.ToUserId)
                            .GroupBy(x => x.ToUserId)
                            .Select(g => g.First().CurentlyAt)
                            .ToList();
                    }
                    else if (ticket.Status == "InQAReview")
                    {
                        currentlyAtList = ticket.TicketHistories
                            .Where(x => x.IsActive && x.CurrentlyAtRole == "QA" && x.FromUserId == x.ToUserId)
                            .GroupBy(x => x.ToUserId)
                            .Select(g => g.First().CurentlyAt)
                            .ToList();
                    }
                    else if (ticket.Status == "Fixed")
                    {
                        currentlyAtList = ticket.TicketHistories
                            .Where(x => x.IsActive && x.CurrentlyAtRole == "CLIENT" && x.FromUserId != x.ToUserId)
                            .GroupBy(x => x.ToUserId)
                            .Select(g => g.First().CurentlyAt)
                            .ToList();
                    }
                    else if (ticket.Status == "Closed")
                    {
                        currentlyAtList = ticket.TicketHistories
                            .Where(x => x.IsActive && x.CurrentlyAtRole == "CLIENT" && x.FromUserId == x.ToUserId)
                            .GroupBy(x => x.ToUserId)
                            .Select(g => g.First().CurentlyAt)
                            .ToList();
                    }
                }

                return new TicketReadDTO
                {
                    Id = ticket.Id,
                    TicketCode = ticket.TicketCode,
                    projectName = ticket.Project != null ? ticket.Project.Name : "No Project",
                    priority = ticket.Priority,
                    status = ticket.Status,
                    description = ticket.Description,
                    workingHours = ticket.WorkingHours,
                    ticketSubmittedBy = ticket.TicketSubmittedBy,
                    currentlyAt = currentlyAtList,
                    createdAt = ticket.TicketHistories.OrderBy(x => x.ChangedDate).Select(x => x.ChangedDate).FirstOrDefault(),
                    Attachments = ticket.TicketAttachments.Select(x => new AttachmentReadDTO
                    {
                        AttachmentsIds = x.Id,
                        AttachmentsPath = frontEndUrl + "Attachments" + x.FilePath,
                    }).ToList(),
                };
            }).ToList();
        }

        public async Task<List<AttachmentDto>> GetAttachmentsByIdsAsync(List<int> ids)
        {
            var attachments = await _ticketRepository.GetAttachmentsByIdsAsync(ids);

            var FilePath = _configuration["StaticPaths:TicketAttachments"];

            return attachments.Select(a => new AttachmentDto
            {
                Id = a.Id,
                FileName = a.FileName,
                FilePath = FilePath + a.FilePath
            }).ToList();
        }

        public async Task<(bool IsSuccess, string message)> CreateTicket(CreateAndUpdateTicketDTO ticket)
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value; 

            if (string.IsNullOrEmpty(userId))
                return (false, "User not logged in.");

            if (ticket.status != "Open")
                return (false, "A ticket can only be created when its status is 'Open'.");

            int ticketSubmittedBy = 0;
            if (int.TryParse(userId, out int parsedId))
            {
                ticketSubmittedBy = parsedId;
            }

            if (ticket.FilePath != null && ticket.FilePath.Any())
            {
                var result = await CheckAttachments(ticket.FilePath);
                if (!result.isSucess)
                    return (false, result.message);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                string ticketCode = await generateticketcode(ticket.projectId, ticketSubmittedBy);

                Ticket obj = new Ticket
                {
                   TicketCode = ticketCode,
                   ProjectId = ticket.projectId,
                   Priority = ticket.priority,
                   Status = ticket.status,
                   Description = ticket.description,
                   TicketSubmittedBy = ticketSubmittedBy,
                   WorkingHours = ticket.workingHours           
                };
               
                await _ticketRepository.CreateTicketAsync(obj);
               
                await UploadTicketAttachmentsAsync(obj.Id, ticket.FilePath, userId);
                
                var result1 = await _ticketHistoryService.CreateTicketHistory( ticket.projectId, obj.Id, ticketSubmittedBy);
               
                if (!result1.IsSuccess)
                {
                    await transaction.RollbackAsync(); 
                    return (false, result1.message);
                }

                await transaction.CommitAsync(); 
                return (true, "Ticket created successfully.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, "An error occurred while creating the ticket.");
            }
        }

        private async Task<string> generateticketcode(int projectid, int userId)
        {
            string projectName = await _ticketRepository.GetProjectNameByPorjectId(projectid);
            string username = await _ticketRepository.GetUserNameByUserId(userId);
            List<string> ticketNumbers = await _ticketRepository.GetTicketNumberByUserId(userId);

            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(username))
                return "";

            var projectWords = projectName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var projectInitials = string.Concat(projectWords.Select(w => w[0])).ToUpper();

            var userWords = username.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var userInitials = string.Concat(userWords.Select(w => w[0])).ToUpper();

            List<int> numericCodes = ticketNumbers
                .Select(tn => tn.Length >= 4 && int.TryParse(tn[^4..], out int n) ? n : 0)
                .ToList();

            int nextCode = numericCodes.Any() ? numericCodes.Max() + 1 : 1;

            string codeNumber = nextCode.ToString("D4"); 

            string finalTicketCode = $"{projectInitials}-{userInitials}-{codeNumber}";

            return finalTicketCode;

        }


        private async Task<(bool isSucess, string message)> CheckAttachments(List<IFormFile>? files)
        {
            string[] allowedExtensions = new[]
           {
                ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".svg",
                ".tif", ".tiff", ".doc", ".docx", ".pdf",
                ".xls", ".xlsx"
            };

            long maxFileSize = 5 * 1024 * 1024;

            foreach (var file in files)
            {

                string extension = Path.GetExtension(file.FileName).ToLower();
                if (!allowedExtensions.Contains(extension))
                {
                    return (false, $"File '{file.FileName}' has an invalid file type. Only images, Word, and PDF files are allowed.");
                }

                if (file.Length > maxFileSize)
                {
                    return (false, $"File '{file.FileName}' exceeds the 5 MB size limit.");
                }
            }
            return (true, "Files is Correct");
        }

        private async Task UploadTicketAttachmentsAsync(int ticketId, List<IFormFile>? files, string userId)
        {
            if (files == null || files.Count == 0)
                return;

            var rootPath = _configuration["StaticPaths:TicketAttachments"];

            // Create main folder path
            string mainFolder = Path.Combine(rootPath, "Attachments");

            // Create ticket-specific folder path
            string ticketFolder = Path.Combine(mainFolder, ticketId.ToString());

            // Ensure the ticket-specific folder exists
            if (!Directory.Exists(ticketFolder))
                Directory.CreateDirectory(ticketFolder);

            foreach (var file in files)
            {
                if (file.Length > 0)
                {
                    string uniqueFileName = $"{Guid.NewGuid()}_{userId}_{file.FileName}";
                    string filePath = Path.Combine(ticketFolder, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var attachment = new TicketAttachment
                    {
                        TicketId = ticketId,
                        FileName = file.FileName,
                        FilePath = $"/Attachments/{ticketId}/{uniqueFileName}", // <-- Updated path
                        ContentType = file.ContentType,
                        FileSize = file.Length,
                        UploadDate = DateTimeOffset.UtcNow,
                        UploadedBy = int.Parse(userId)
                    };

                    await _ticketRepository.CreateTicketAttachmentAsync(attachment);
                }
            }
        }


        public async Task<TicketReadByIdDTO> GetTicketById(int id)
        {
            var row = await _ticketRepository.GetTicketByIdAsync(id);

            var CurrentUserId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;
            //  var FilePath = _configuration["StaticPaths:TicketAttachments"];
            var frontEndUrl = _configuration["EmailSettings:Front-end"];


            if (string.IsNullOrEmpty(CurrentUserId))
                return null;

            int UserId = 0;
            if (int.TryParse(CurrentUserId, out int parsedId))
            {
                UserId = parsedId;
            }

            List<int> ResourceOwnerId = await _ticketRepository.GetResourceOwnerByTicketIdAsync(id);

            List<CurrentlyAtUserDTO> currentlyAtList = new();

            if (row.TicketHistories != null)
            {
                IEnumerable<TicketHistory> filtered = Enumerable.Empty<TicketHistory>();

                if (row.Status == "Open" || row.Status == "ReOpen")
                {
                    filtered = row.TicketHistories
                        .Where(x => x.IsActive && x.CurrentlyAtRole == "DEVELOPER" && x.FromUserId != x.ToUserId);
                }
                else if (row.Status == "InProgress")
                {
                    filtered = row.TicketHistories
                        .Where(x => x.IsActive && x.CurrentlyAtRole == "DEVELOPER" && x.FromUserId == x.ToUserId);
                }
                else if (row.Status == "SendToQA")
                {
                    filtered = row.TicketHistories
                        .Where(x => x.IsActive && x.CurrentlyAtRole == "QA" && x.FromUserId != x.ToUserId);
                }
                else if (row.Status == "InQAReview")
                {
                    filtered = row.TicketHistories
                        .Where(x => x.IsActive && x.CurrentlyAtRole == "QA" && x.FromUserId == x.ToUserId);
                }
                else if (row.Status == "Fixed")
                {
                    filtered = row.TicketHistories
                        .Where(x => x.IsActive && x.CurrentlyAtRole == "CLIENT" && x.FromUserId != x.ToUserId);
                }
                else if (row.Status == "Closed")
                {
                    filtered = row.TicketHistories
                        .Where(x => x.IsActive && x.CurrentlyAtRole == "CLIENT" && x.FromUserId == x.ToUserId);
                }

                currentlyAtList = filtered
                    .GroupBy(x => x.ToUserId)
                    .Select(g => g.First())
                    .Select(x => new CurrentlyAtUserDTO
                    {
                        UserId = x.ToUserId,
                        UserName = x.CurentlyAt
                    })
                    .ToList();
            }

            List<UserDropDownDTO> availableUsers = new();

            if (ResourceOwnerId.Count > 0 && ResourceOwnerId.Contains(UserId))
            {
                var userIdAndName = await _ticketStatusUpdateRepository.GetUserIdAndRoleByTicketIdAsync(id);

                availableUsers = userIdAndName.Select(u => new UserDropDownDTO
                {
                    UserId = u.UserId,
                    UserName = u.UserName
                }).ToList();
            }

            TicketReadByIdDTO obj = new TicketReadByIdDTO
            {
                Id = row.Id,
                projectName = row.Project.Name,
                TicketCode = row.TicketCode,
                priority = row.Priority,
                status = row.Status,
                description = row.Description,
                workingHours = row.WorkingHours,
                currentlyAt = currentlyAtList,
                Attachments = row.TicketAttachments.Select(x => new AttachmentReadByIdDTO
                {
                    AttachmentsIds = x.Id,
                    AttachmentsPath = frontEndUrl + "Attachments" + x.FilePath,
                }).ToList(),
                availableUsers = availableUsers,
            };
            return obj;
        }

        public async Task<(bool isSuccess, string message)> DeleteAttachmentsByIds(List<int> ids)
        {
            var attachments = await _context.TicketAttachments
                                 .Where(a => ids.Contains(a.Id))
                                 .ToListAsync();

            if (attachments == null || attachments.Count == 0)
                return (false, "No matching attachments found.");

            var rootPath = _configuration["StaticPaths:TicketAttachments"];

            foreach (var attachment in attachments)
            {
                var fullPath = Path.Combine(rootPath, attachment.FilePath.TrimStart('/').Replace("/", "\\"));

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }

            _context.TicketAttachments.RemoveRange(attachments);
            await _context.SaveChangesAsync();

            return (true, "Attachments deleted successfully.");
        }


        public async Task<(bool isSuccess, string message)> UpdateTicket(TicketUpdateDTO dto)
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;

            if (dto.filePath != null && dto.filePath.Any())
            {
                var result = await CheckAttachments(dto.filePath);
                if (!result.isSucess)
                    return (false, result.message);
            }

            var row = await _ticketRepository.GetTicketByIdAsync(dto.id);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            { 
                 if (row == null)
                     return (false, "Ticket not found");
                
                 row.Priority = dto.priority;
                 row.Status = dto.status;
                 row.Description = dto.description;
                 row.WorkingHours = dto.workingHours;
                
                 await _context.SaveChangesAsync();
                
                 var oldAttachments = await _ticketRepository.GetAttachmentsByTicketIdAsync(dto.id);
                
                 var toDelete = oldAttachments
                                 .Where(a => !dto.retainedAttachmentIds.Contains(a.Id))
                                 .ToList();

                var rootPath = _configuration["StaticPaths:TicketAttachments"];

                foreach (var old in toDelete)
                 {
                     var fullPath = Path.Combine(rootPath, old.FilePath.TrimStart('/').Replace("/", "\\"));
                     if (File.Exists(fullPath))
                         File.Delete(fullPath);
                
                     await _ticketRepository.DeleteTicketAttachmentAsync(old.Id);
                 }
                
                 if (dto.filePath != null && dto.filePath.Any())
                 {
                     await UploadTicketAttachmentsAsync(dto.id, dto.filePath, userId);
                 }

                await transaction.CommitAsync();
                 return (true, "Ticket updated successfully");
            }
            catch
            {
                await transaction.RollbackAsync();
                return (false, "An error occurred while Updateing the ticket.");
            }
        }

        public async Task<(bool isSuccess, string message)> DeleteTicketById(int id)
        {
            var row = await _ticketRepository.GetDeleteTicketsByIdsAsync(id);

            if (row == null)
            {
                return (false, "Ticket not found");
            }

            if (row.TicketHistories != null || row.TicketHistories.Any())
            {
                var getTicketHistory = row.TicketHistories.Select(x => new
                {
                    isActive = x.IsActive,
                }).ToList();

                if (getTicketHistory.Any(x => x.isActive == false))//is ko complete krna he bat me 
                {
                    return (false, "This ticket has active history records and cannot be deleted.");
                }
            }

            var delete = await _ticketRepository.DeleteTicketAsync(id);

            if (delete == false)
            {
                return (false, "Ticket not found.");
            }

            return (true, "Ticket and its related records deleted successfully.");
        }

        //------------------------------Enums Section----------------------------//

        private List<string> GetPriorities()
        {
            var priorityNames = Enum.GetNames(typeof(Priority)).ToList();
            return priorityNames;
        }

        private List<string> GetStatus()
        {
            var statusNames = Enum.GetNames(typeof(TicketStatus)).ToList();
            return statusNames;
        }

        public async Task<CreateTicketDetailDto> GetCreateTicketDetailDtos()
        {
            var priorities = GetPriorities();
            var status = GetStatus();

            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;

            int UserId = 0;
            if (int.TryParse(userId, out int parsedId))
            {
                UserId = parsedId;
            }

            var projectNames = await _ticketRepository.GetProjectNameByUserId(UserId);

            if (projectNames == null || !projectNames.Any())
            {
                return new CreateTicketDetailDto();
            }

            CreateTicketDetailDto obj = new CreateTicketDetailDto
            {
                Priority = priorities,
                Status = status,
                Projects = projectNames.Select(x => new CreateTciketProjectDTO
                {
                    id = x.Id,
                    name = x.Name
                }).ToList()
            };
            return obj;
        }
    }
}
