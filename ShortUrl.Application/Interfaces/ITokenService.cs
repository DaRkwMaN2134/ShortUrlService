using ShortUrl.Domain.Models;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace ShortUrl.Application.Interfaces
{
    public interface ITokenService
    {
        public Task<string> GenerateAsync(long id);
    }
}
