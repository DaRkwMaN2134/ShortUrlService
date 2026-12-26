using System;
using System.Collections.Generic;
using System.Text;

namespace ShortUrl.Application.DTO
{
    public record class UserLoginDTO(string UserId, string Password);
}
