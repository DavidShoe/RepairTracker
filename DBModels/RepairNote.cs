using System;
using System.Collections.Generic;

namespace RepairTracker.DBModels
{

    public partial class RepairNote
    {
        public RepairNote()
        {
        }
        public RepairNote(int repairId)
        {
            RepairId = repairId;
            NoteDate = DateTime.Now;
        }

        public int RepairNoteId { get; set; }

        public int RepairId { get; set; }

        public DateTime NoteDate { get; set; }

        public string UserId { get; set; } = null!;

        public string? Note { get; set; }

        public virtual Repair Repair { get; set; } = null!;

        public virtual AspNetUser User { get; set; } = null!;
    }
}