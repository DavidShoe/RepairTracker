using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RepairTracker.DBModels
{

    public partial class Technician
    {
        public decimal HourlyRate { get; set; }

        // Link to ASP.NET Identity User
    public string UserId { get; set; } = null!;


        public virtual ICollection<RepairNote> RepairNotes { get; set; } = new List<RepairNote>();

        public virtual ICollection<Repair> Repairs { get; set; } = new List<Repair>();

        public virtual ICollection<WallTime> WallTimes { get; set; } = new List<WallTime>();

		public virtual AspNetUser User { get; set; } = null!;
    }
}