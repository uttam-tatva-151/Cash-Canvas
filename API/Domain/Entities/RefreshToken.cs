using System;
using System.Collections.Generic;
using CashCanvas.Core.Entities;

namespace CashCanvas.Data.Models
{
    public partial class RefreshToken
    {
        public Guid TokenId { get; set; }

        public DateTime CreatedAt { get; set; }

        public string CreatedByIp { get; set; } = null!;

        public DateTime ExpirationTime { get; set; }

        public bool IsActive { get; set; }

        public bool IsRevoked { get; set; }

        public DateTime? RevokedAt { get; set; }

        public string? RevokedByIp { get; set; }

        public string Token { get; set; } = null!;

        public Guid UserId { get; set; }

        public virtual User User { get; set; } = null!;
    }
}
