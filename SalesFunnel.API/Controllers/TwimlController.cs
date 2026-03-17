using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace SalesFunnel.API.Controllers;

/// <summary>
/// Serves TwiML XML consumed by Twilio during outbound voice calls.
/// The message is passed as a URL-safe base64 query parameter so no
/// server-side state is required.
/// </summary>
[ApiController]
[Route("twiml")]
public class TwimlController : ControllerBase
{
    // GET /twiml/say?msg=<base64url-encoded-text>
    [HttpGet("say")]
    [Produces("application/xml")]
    public IActionResult Say([FromQuery] string msg)
    {
        string message;
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(msg);
            message = System.Text.Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            message = "Hello, this is a follow-up from your sales team. Please check your email for more details.";
        }

        // Sanitise for XML
        message = System.Security.SecurityElement.Escape(message) ?? message;

        var twiml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <Response>
              <Say voice="alice" language="en-US">{message}</Say>
              <Pause length="1"/>
              <Say voice="alice" language="en-US">
                If you would like to speak with someone, please call us back or reply to our email. Thank you, and have a great day.
              </Say>
            </Response>
            """;

        return Content(twiml, "application/xml");
    }

    // POST /twiml/status  — Twilio calls this with call status updates
    [HttpPost("status")]
    public IActionResult StatusCallback(
        [FromForm] string? CallSid,
        [FromForm] string? CallStatus,
        [FromForm] string? To)
    {
        // Log the call outcome (answered, no-answer, busy, failed, etc.)
        // TODO: persist to LeadActivity using lead matched by phone number
        return Ok();
    }
}
