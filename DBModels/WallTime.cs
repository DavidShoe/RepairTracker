using System;
using System.Collections.Generic;

namespace RepairTracker.DBModels
{

    public partial class WallTime
    {
        public int WallTimeId { get; set; }

        public int RepairId { get; set; }

        public string UserId { get; set; } = null!;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public virtual Repair Repair { get; set; } = null!;

        public virtual AspNetUser User { get; set; } = null!;
    }
}