using MediatR;
using ShortUrl.Application.UseCases.AnonymousUserLogin;
using ShortUrl.Presentation.Attributes;

namespace ShortUrl.Presentation.Endpoints
{
    public static class CreateEndpoints
    {
        public static void CreatingEndpoints(this WebApplication app)
        {
            app.MapPost("/s/create", CreateUserEndpoint).WithMetadata(new SkipDeviceCheckAttribute());
        }

        private static async Task<IResult> CreateUserEndpoint(HttpContext context,
            CancellationToken cancellationToken, ISender sender)
        {
            if (context.User.Identity?.IsAuthenticated == true) return Results.Ok();
            if (context.Request.Cookies.ContainsKey("jwt-token"))
            {
                context.Response.Cookies.Delete("jwt-token", new CookieOptions
                {
                    Path = "/",
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict
                });
            }

            if (context.Request.Cookies.TryGetValue("DeviceId", out var existingId) && !string.IsNullOrEmpty(existingId) 
                && Guid.TryParse(existingId, out _))
            {
                var existingCommand = new AnonymousUserLoginCommand(existingId);
                await sender.Send(existingCommand, cancellationToken);
                return Results.Ok();
            }

            var deviceId = Guid.NewGuid().ToString();
            var request = new AnonymousUserLoginCommand(deviceId);

            await sender.Send(request, context.RequestAborted);

            context.Response.Cookies.Append("DeviceId", deviceId, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddYears(1)
            });


            return Results.Ok();
        }
    }
}