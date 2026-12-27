using MediatR;
using ShortUrl.Application.DTO;
using ShortUrl.Application.UseCases.Login;
using ShortUrl.Application.UseCases.Register;
using ShortUrl.Presentation.Attributes;


namespace ShortUrl.Presentation.Endpoints
{

    public static class Auth
    {
        public static void AuthEndpoints(this WebApplication app)
        {
            app.MapPost("/register", RegisterEndpoint);
            app.MapPost("/login", LoginEndpoint).WithMetadata(new SkipDeviceCheckAttribute());
            app.MapGet("/logout", LogoutEndpoint).WithMetadata(new SkipDeviceCheckAttribute());
        }


        private static async Task<IResult> RegisterEndpoint(UserRegisterDTO registerDTO, HttpContext context, CancellationToken cancellationToken, ISender sender)
        {
            var deviceId = context.Items["DeviceId"].ToString();

            var request = new RegisterCommand(deviceId, registerDTO.Username, registerDTO.UserId, registerDTO.Password);

            var token = await sender.Send(request, cancellationToken);

            if(string.IsNullOrEmpty(token)) return Results.BadRequest();

            context.Response.Cookies.Append("jwt-token", token, new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddDays(7)
            });

            context.Response.Cookies.Delete("DeviceId", new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
            });


            return Results.Ok();
                

 
        }

        private static async Task<IResult> LoginEndpoint(HttpContext context, UserLoginDTO loginDTO, CancellationToken cancellationToken, ISender sender)
        {

            var request = new LoginCommand(loginDTO.UserId, loginDTO.Password);

            var token = await sender.Send(request, cancellationToken);

            if (string.IsNullOrEmpty(token)) return Results.Unauthorized();

            context.Response.Cookies.Append("jwt-token", token, new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddDays(7)
            });



            context.Response.Cookies.Delete("DeviceId", new CookieOptions
            {
                Path = "/", 
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
            });

            return Results.Ok();
        }

        private static async Task<IResult> LogoutEndpoint(HttpContext context, CancellationToken cancellationToken)
        {
            context.Response.Cookies.Delete("jwt-token", new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict
            });
            return Results.Ok();
        }

    }
}
