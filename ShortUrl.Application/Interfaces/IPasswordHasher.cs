using System;
using System.Collections.Generic;
using System.Text;

namespace ShortUrl.Application.Interfaces
{
    public interface IPasswordHasher
    {
        public Task<string> HashPasswordAsync(string password);
        public Task<bool> VerifyPasswordAsync(string password, string passwordHash);
    }
}
