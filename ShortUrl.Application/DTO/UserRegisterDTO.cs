using System;
using System.Collections.Generic;
using System.Text;

namespace ShortUrl.Application.DTO
{
    public record class UserRegisterDTO(string Username, string UserId, string Password);
}
