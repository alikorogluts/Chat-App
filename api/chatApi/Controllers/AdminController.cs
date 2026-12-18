using chatApi.Dto.AdminDtos;
using chatApi.Entity;
using chatApi.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.Text.Json;

namespace chatApi.Controllers
{
    [Route("api/[controller]")]
    [Authorize(Roles = nameof(Role.admin))]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly IAdminAccessValidator _adminAccessValidator;
        private readonly IAdminDashboard _adminDashboard;
        private readonly IAdminComplaints _adminComplaints;
        private readonly IAdminUsers _adminUsers;
        private readonly IAdminBackgrounds _adminBackgrounds;
        private readonly IAdminLogs _logService;
        public AdminController(IAdminAccessValidator adminAccessValidator, IAdminDashboard adminDashboard, IAdminComplaints adminComplaints, IAdminUsers adminUsers, IAdminBackgrounds adminBackgrounds, IAdminLogs logService)
        {
            _adminAccessValidator = adminAccessValidator;
            _adminDashboard = adminDashboard;
            _adminComplaints = adminComplaints;
            _adminUsers = adminUsers;
            _adminBackgrounds = adminBackgrounds;
            _logService = logService;
        }

        [HttpGet("IsAdmin")]
        public async Task<IActionResult> IsAdmin()
        {
            var isAdmin = await _adminAccessValidator.ValidateAdminAccessAsync(User);
            return Ok(new { isAdmin });
        }

        /// <summary>
        /// /// Gets the admin dashboard data.
        /// </summary>
        /// <returns></returns>
        [HttpGet("GetDashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var dashboardData = _adminDashboard.GetAdminDashBoardAsync().Result;
            return Ok(dashboardData);
        }

        /// <summary>
        /// /// complaints.
        /// </summary>
        /// <returns></returns>
        [HttpGet("GetComplaints")]

        public async Task<IActionResult> GetComplaints()
        {
            var compaints = await _adminComplaints.GetComplaints();

            return Ok(compaints);
        }

        [HttpPut("UpdateComplaints")]
        public async Task<IActionResult> UpdateComplaints(int ComplaintsId, ComplaintStatus status)
        {
            var result = await _adminComplaints.UpdateComplaints(ComplaintsId, status);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpDelete("DeleteComplaints")]
        public async Task<IActionResult> DeleteComplaints(int ComplaintsId)
        {
            var result = await _adminComplaints.DeleteComplaints(ComplaintsId);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        /// <summary>
        /// /// users.
        /// </summary>
        /// <returns></returns>

        [HttpGet("GetUsers")]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _adminUsers.GetUsers();
            return Ok(users);
        }

        [HttpPut("UpdateUserRole")]
        public async Task<IActionResult> UpdateUserRole(int userId, Role role)
        {
            var result = await _adminUsers.UpdateUserRole(userId, role);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpPut("SuspendUser")]
        public async Task<IActionResult> SuspendUser(int userId)
        {
            var result = await _adminUsers.SuspendUser(userId);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);

        }

        [HttpGet("GetBackgrounds")]
        public async Task<IActionResult> GetBackgrounds()
        {
            var backgrounds = await _adminBackgrounds.GetBackgroundsAsync();
            return Ok(backgrounds);
        }

        [HttpPost("AddBackground")]
        public async Task<IActionResult> AddBackground(string mobileUrl, string webUrl)
        {
            var result = await _adminBackgrounds.AddBackgroundAsync(mobileUrl, webUrl);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }
        [HttpDelete("DeleteBackground")]
        public async Task<IActionResult> DeleteBackground(int id)
        {
            var result = await _adminBackgrounds.DeleteBackgroundAsync(id);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }
        [HttpPut("UpdateBackground")]
        public async Task<IActionResult> UpdateBackground(int id, string mobileUrl, string webUrl)
        {
            var result = await _adminBackgrounds.UpdateBackgroundAsync(id, mobileUrl, webUrl);
            if (result.Success)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [HttpGet("GetAllLogs")]
        public async Task<IActionResult> GetAllLogs([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            try
            {
                var logs = await _logService.GetAllLogsAsync(fromDate, toDate);
                return Ok(logs);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Admin request failed");
                return StatusCode(500);
            }
        }

    }
}
