using DeviceDetectorNET.Class.Device;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using System.Net.Sockets;
using System.Security.Claims;
using TeknolojeSP.DTOs.CommentDTO;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;

namespace TeknolojeSP.Services
{
    public interface ICommentService
    {
        Task<List<CommentReadDTO>> GetAllComments(int Ticketid);

        Task<(bool isSucess, string messege)> CreateComment(CommentCreateDTO dto);

        Task<(bool isSucess, string messege)> DeleteCommentById(int id);
    }

    public class CommentService : ICommentService
    {
        private readonly ICommentRepository _commentRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        IWebHostEnvironment _env;

        public CommentService(ICommentRepository commentRepository, IWebHostEnvironment webHostEnvironment, IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _commentRepository = commentRepository;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _env = webHostEnvironment;
        }

        public async Task<List<CommentReadDTO>> GetAllComments(int Ticketid) 
        {
            var comments = await _commentRepository.GetAllCommentAsync(Ticketid);
            // var FilePath = _configuration["StaticPaths:TicketAttachments"];
            var frontEndUrl = _configuration["EmailSettings:Front-end"];
            return comments.Select(x => new CommentReadDTO
            {
                commentId = x.Id,
                userId = x.UserId,
                userName = x.User?.FirstName + " " + x.User?.LastName,
                messages = x.Message,
                timestamp = x.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                CommentAttachments = x.CommentAttachments.Select(a => new CommentAttachmentDTO
                {
                    Id = a.Id,
                    FileName = a.FileName,
                    attachments = frontEndUrl + "Attachments" + a.FilePath,
                }).ToList()
            }).ToList();
        }

        public async Task<(bool isSucess, string messege)> CreateComment(CommentCreateDTO dto)
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirst("uid")?.Value;

            string ticket = await _commentRepository.GetTicket(dto.TicketId);

            if (ticket == "Closed" )
                return (false, $"This Ticket is Closed Please Create New Ticket For Comment");

            int ticketSubmittedBy = 0;
            if (int.TryParse(userId, out int parsedId))
            {
                ticketSubmittedBy = parsedId;
            }

            if (dto.attachments != null && dto.attachments.Any())
            {
                var result = await CheckAttachments(dto.attachments);
                if (!result.isSucess)
                    return (false, result.message);
            }

            Comment obj = new Comment()
            {
                Message = dto.messages,
                UserId = ticketSubmittedBy,
                TicketId = dto.TicketId,
                CreatedAt = DateTimeOffset.UtcNow,
            };

            await _commentRepository.CreateCommentAsync(obj);

            if(dto.attachments != null && dto.attachments.Count > 0)
            {
                await UploadTicketAttachmentsAsync(dto.attachments, obj.Id, dto.TicketId, userId);
            }

            return (true, "Your comment has been posted successfully.");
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

        private async Task UploadTicketAttachmentsAsync(List<IFormFile>? files, int CommentId, int ticketId, string userId)
        {
            var rootPath = _configuration["StaticPaths:TicketAttachments"];

            string folder = Path.Combine(rootPath, "Attachments", ticketId.ToString());

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            foreach (var file in files)
            {
                if (file.Length > 0)
                {
                    var originalFileName = Path.GetFileName(file.FileName);
                    string uniqueFileName = $"{Guid.NewGuid()}_{userId}_{originalFileName}";
                    string filePath = Path.Combine(folder, uniqueFileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var attachment = new CommentAttachment
                    {
                        CommentId = CommentId,
                        FileName = file.FileName,
                        FilePath = $"/Attachments/{ticketId}/{uniqueFileName}",
                        ContentType = file.ContentType,
                        UploadedAt = DateTimeOffset.UtcNow,
                    };

                    await _commentRepository.CreateTicketAttachmentAsync(attachment);
                }
            }
        }

        public async Task<(bool isSucess, string messege)> DeleteCommentById(int id) 
        {
            var (found, attachments) = await _commentRepository.GetDeleteCommentByIdsAsync(id);

            if (!found)
                return (false, "Comment not found");

            if (attachments != null && attachments.Any())
            {
                var rootPath = _configuration["StaticPaths:TicketAttachments"];

                foreach (var attachment in attachments)
                {
                    var sanitizedFilePath = attachment.FilePath.TrimStart('/', '\\');
                    var fullPath = Path.Combine(rootPath, sanitizedFilePath);

                    if (File.Exists(fullPath))
                    {
                        File.Delete(fullPath);
                    }
                }
            }
            return (true, "Comment and attachments deleted successfully");
        }
    }
}
