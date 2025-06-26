using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RepairTracker.DBModels
{

    public partial class Repair
    {
        public int RepairId { get; set; }

        [Display(Name = "Game: ")]
        public int GameId { get; set; }

        [Display(Name = "Tech: ")]
        /// <summary>
        /// Lead tech
        /// </summary>
        public string UserId { get; set; } = null!;


        public DateOnly? FinishedDate { get; set; }
        [Display(Name = "Received Date")]

        public DateOnly? ReceivedDate { get; set; }
        /// <summary>
        /// Who brought this to our attention.  Most times will be same as AddressID
        /// </summary>
        public string? ClientId { get; set; }

        [Display(Name = "Owner: ")]
        /// <summary>
        /// Who owns this item
        /// </summary>
        public string OwnerId { get; set; } = null!;


        [Display(Name = "Start Date")]
        public DateTime? StartDate { get; set; }

        [Display(Name = "Customer States")]
        public String? CustomerStates { get; set; }

        public virtual AspNetUser? Client { get; set; }
        public virtual AspNetUser? Owner { get; set; }
        public virtual Game Game { get; set; } = null!;


        public virtual ICollection<RepairNote> RepairNotes { get; set; } = new List<RepairNote>();

        public virtual ICollection<RepairPart> RepairParts { get; set; } = new List<RepairPart>();

        public virtual Technician User { get; set; } = null!;

        public virtual ICollection<WallTime> WallTimes { get; set; } = new List<WallTime>();
    }
}