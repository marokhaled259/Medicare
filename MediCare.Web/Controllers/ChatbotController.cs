using MediCare.Services.DTOs.Chatbot;
using MediCare.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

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
        // The widget sends the antiforgery token in the "RequestVerificationToken" header.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("chatbot")]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                var error = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage;
                return BadRequest(new { error = string.IsNullOrWhiteSpace(error) ? "Message is required." : error });
            }

            var result = await _chatbotService.SendMessageAsync(request);
            if (!result.IsSuccess || result.Data == null)
                return StatusCode(503, new { error = result.Message });

            return Ok(result.Data);
        }
    }
}
