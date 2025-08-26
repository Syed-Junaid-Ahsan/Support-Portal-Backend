using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TeknolojeSP.Services;

namespace TeknolojeSP.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;
        private readonly IAdminDashboardService _adminDashboardService;

        public DashboardController(IDashboardService DashboardService, IAdminDashboardService adminDashboardService)
        {
            _dashboardService = DashboardService;
            _adminDashboardService = adminDashboardService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetFullDashboard()
        {
            var data = await _dashboardService.GetFullDashboardData();
            if (data == null)
                return BadRequest("Dashboard data could not be loaded. Please try again or contact support.");

            return Ok(data);
        }

        [HttpGet("GetAdminDashboard")]
        public async Task<IActionResult> GetAdminDashboard()
        {
            var data = await _adminDashboardService.GetAllDashboard();
            if (data == null)
                return BadRequest("AdminDashboard data could not be loaded. Please try again or contact support.");

            return Ok(data);
        }


        [HttpGet("GetAdminDashboardById")]
        public async Task<IActionResult> GetAdminDashboardBy(int GroupId)
        {
            var data = await _adminDashboardService.GetAdminDashboardByGroup(GroupId);
            if (data == null)
                return BadRequest("Data could not be loaded. Please try again or contact support.");

            return Ok(data);
        }
    }
}
