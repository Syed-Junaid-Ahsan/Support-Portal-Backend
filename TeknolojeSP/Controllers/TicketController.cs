using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.DTOs.CommentDTO;
using TeknolojeSP.DTOs.TicketDTO;
using TeknolojeSP.DTOs.TicketStatusUpdateDTO;
using TeknolojeSP.Enums;
using TeknolojeSP.Services;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TicketController : ControllerBase
    {
        private readonly ITicketService _ticketService;
        private readonly ICommentService _CommentService;
        private readonly ITicketStatusUpdateService _ticketStatusUpdateService;
        private readonly ITicketHistoryService _ticketHistoryService;
        private readonly IUpdateCurrentlyAtService _updateCurrentlyAtService;

        public TicketController(ITicketService ticketService, ICommentService commentService, ITicketStatusUpdateService ticketStatusUpdateService, ITicketHistoryService ticketHistoryService, IUpdateCurrentlyAtService updateCurrentlyAtService)
        {
            _ticketService = ticketService;
            _CommentService = commentService;
            _ticketStatusUpdateService = ticketStatusUpdateService;
            _ticketHistoryService = ticketHistoryService;
            _updateCurrentlyAtService = updateCurrentlyAtService;
        }

        [Authorize(Policy = "Permission:tickets.view")]
        [HttpGet]
        public async Task<IActionResult> GetAllTickets()
        {
            var tickets = await _ticketService.GetAllTickets();
            if (tickets == null || !tickets.Any())
            {
                return NotFound(new { message = "No tickets found." });
            }
            return Ok(tickets);
        }

        [HttpPost("getAtttachments")]
        public async Task<ActionResult<List<AttachmentDto>>> GetAttachmentsByIds([FromBody] List<int> ids)
        {
            if (ids == null || !ids.Any())
                return BadRequest("No attachment IDs provided.");

            var result = await _ticketService.GetAttachmentsByIdsAsync(ids);
            return Ok(result);
        }

        [Authorize(Policy = "Permission:tickets.create")]
        [HttpPost]
        public async Task<IActionResult> CreateTicket(CreateAndUpdateTicketDTO Dto)
        {
            var result = await _ticketService.CreateTicket(Dto);

            if (!result.IsSuccess)
                return Conflict(new { message = result.message, success = false });

            return StatusCode(201, new { message = result.message, success = true });
        }

        [Authorize(Policy = "Permission:tickets.view")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetTicketById(int id)
        {
            var ticket = await _ticketService.GetTicketById(id);
            if (ticket == null)
            {
                return NotFound(new { message = "Ticket not found." });
            }
            return Ok(ticket);
        }

        [Authorize(Policy = "Permission:tickets.edit")]
        [HttpPut]
        public async Task<IActionResult> UpdateTicket(TicketUpdateDTO dto)
        {
            var result = await _ticketService.UpdateTicket(dto);

            if (!result.isSuccess)
                return BadRequest(new { message = result.message });

            return Ok(new { message = result.message });

        }

        [HttpPost("DeleteAtttachments")]
        public async Task<ActionResult<List<AttachmentDto>>> DeleteAttachmentsByIds([FromBody] List<int> ids)
        {
            if (ids == null || !ids.Any())
                return BadRequest("No attachment IDs provided.");

            var result = await _ticketService.DeleteAttachmentsByIds(ids);

            if (!result.isSuccess)
                return NotFound(new { message = result.message, success = false });

            return Ok(new { message = result.message, success = true });
        }

        [Authorize(Policy = "Permission:tickets.delete")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTicket(int id)
        {
            var result = await _ticketService.DeleteTicketById(id);

            if (!result.isSuccess)
                return NotFound(new { message = result.message, success = false });

            return Ok(new { message = result.message, success = true });
        }

        [Authorize(Policy = "Permission:tickets.view")]
        [HttpGet("GetCreateTicketDetails")]
        public async Task<IActionResult> GetCreateTicketDetails()
        {
            var result = await _ticketService.GetCreateTicketDetailDtos();

            if ((result.Projects == null || !result.Projects.Any()) && (result.Priority == null || !result.Priority.Any()) && (result.Status == null || !result.Status.Any()))
            {
                return NotFound(new { message = "No details found." });
            }
            return Ok(result);
        }

        //------------------------------Comment Section----------------------------//

        [Authorize(Policy = "Permission:tickets.comments.view")]
        [HttpGet("GetAllComments")]
        public async Task<IActionResult> GetAllComment(int Ticketid)
        {
            return Ok(await _CommentService.GetAllComments(Ticketid));
        }

        [Authorize(Policy = "Permission:tickets.comments.create")]
        [HttpPost("CreateComments")]
        public async Task<IActionResult> CreateComment(CommentCreateDTO dto)
        {
            var result = await _CommentService.CreateComment(dto);

            if (!result.isSucess)
                return NotFound(new { message = result.messege, success = false });

            return Ok(new { message = result.messege, success = true });
        }

        [Authorize(Policy = "Permission:tickets.comments.delete")]
        [HttpDelete("DeleteComments")]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var result = await _CommentService.DeleteCommentById(id);

            if (!result.isSucess)
                return NotFound(new { message = result.messege, success = false });

            return Ok(new { 
                message = result.messege, 
                success = true 
            });
        }
        //----------------------------- TicketTimeLine --------------------------------//

        [HttpGet("GetTicketFullDetail")]
        public async Task<IActionResult> GetTicketFullDetail(int ticketId)
        {
            var result = await _ticketHistoryService.GetFullTicketDetailsAsync(ticketId);
            return Ok(result);
        }

        //----------------------------- TicketStatusUpdate --------------------------------//

        [HttpPost("UpdateTicketStatus")]
        public async Task<IActionResult> UpdateTicketStatus(TicketStatusUpdateDTO dto)
        {
           var result = await _ticketStatusUpdateService.UpdateTicketAndTicketHistoryStatus(dto);
            if (!result.isSuccess)
                return NotFound(new { message = result.message, success = false });

            return Ok(new { message = result.message, success = true });
        }

        //----------------------------- TicketCurrentlyATUpdate --------------------------------//


        [HttpPost("UpdateTicketCurrentlyAt")]
        public async Task<IActionResult> UpdateCurrentlyAT(TicketCurrentlyAtUpdateDTO dto)
        {
            var result = await _updateCurrentlyAtService.UpdateTicketCurrentlyAt(dto);
            if (!result.isSuccess)
                return NotFound(new { message = result.message, success = false });

            return Ok(new { message = result.message, success = true });
        }
    }
}
