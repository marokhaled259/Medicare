using MediCare.Services.DTOs.Chatbot;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class ChatbotController : Controller
    {
        private readonly IChatbotService _chatbotService;

        public ChatbotController(IChatbotService chatbotService)
        {
            _chatbotService = chatbotService;
        }

        // POST: /Chatbot/SendMessage
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { error = "Message is required." });

            var result = await _chatbotService.SendMessageAsync(request);
            if (!result.IsSuccess || result.Data == null)
                return StatusCode(500, new { error = result.Message });

            return Ok(result.Data);
        }
    }
}