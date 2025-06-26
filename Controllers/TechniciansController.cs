using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RepairTracker.DBModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Azure.Identity;
using System.CodeDom;
using System.Diagnostics;
using RepairTracker.Areas.Identity.Data;


namespace RepairTracker.Controllers
{
    public class TechniciansViewModel
    {
        private readonly GameRepairContext _context;
        public TechniciansViewModel(GameRepairContext context)
        {
            _context = context;
        }
        public string UserId { get; set; } = "";
        public string Name
        {
            get
            {
                var user = _context.AspNetUsers
                    .FirstOrDefault(m => m.Id == UserId);

                if (user is null)
                {
                    Debug.WriteLine($"User with ID {UserId} not found.");
                    return "Unknown User";
                }
                else
                {
                    return user?.UserName ?? "Unknown User";
                }

            }
        }
        public decimal HourlyRate { get; set; }
    }

    public class TechniciansController : Controller
    {
        private readonly GameRepairContext _context;
        private readonly UserManager<RepairTrackerUser> _userManager;

        public TechniciansController(GameRepairContext context, UserManager<RepairTrackerUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Technicians
        public async Task<IActionResult> TechIndex()
        {
            return View(await _context.Technicians.ToListAsync());
        }

        // GET: Technicians/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var technician = await _context.Technicians
                .FirstOrDefaultAsync(m => m.UserId == id);
            if (technician == null)
            {
                return NotFound();
            }

            return View(technician);
        }

        // GET: Technicians/Create
        public IActionResult Create()
        {
            var users = _userManager.Users.ToList();
            ViewData["IdentityUserId"] = new SelectList(users, "Id", "Email");
            return View();
        }

        // POST: Technicians/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TechnicianId,TechnicianName,HourlyRate,IdentityUserId")] Technician technician)
        {
            if (string.IsNullOrEmpty(technician.UserId))
            {
                ModelState.AddModelError("IdentityUserId", "A user must be selected.");
            }
            if (ModelState.IsValid)
            {
                _context.Add(technician);
                await _context.SaveChangesAsync();

                // TODO: Add the user to the Technician role
                var user = await _userManager.FindByIdAsync(technician.UserId);
                if (user == null)
                {
                    Debug.WriteLine($"User with ID {technician.UserId} not found.");
                    ModelState.AddModelError("IdentityUserId", "Selected user does not exist.");
                    return View(technician);
                }else
                {
                    await _userManager.AddToRoleAsync(user, "Tech");
                }

                return RedirectToAction(nameof(TechIndex));
            }
            var users = _userManager.Users.ToList();
            ViewData["IdentityUserId"] = new SelectList(users, "Id", "Email", technician.UserId);
            return View(technician);
        }

        // GET: Technicians/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var technician = await _context.Technicians.FindAsync(id);
            if (technician == null)
            {
                return NotFound();
            }
            var users = _userManager.Users.ToList();
            ViewData["IdentityUserId"] = new SelectList(users, "Id", "Email", technician.UserId);
            return View(technician);
        }

        // POST: Technicians/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("TechnicianId,TechnicianName,HourlyRate,IdentityUserId")] Technician technician)
        {
            if (id != technician.UserId)
            {
                return NotFound();
            }
            if (string.IsNullOrEmpty(technician.UserId))
            {
                ModelState.AddModelError("IdentityUserId", "A user must be selected.");
                return View();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(technician);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TechnicianExists(technician.UserId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(TechIndex));
            }
            var users = _userManager.Users.ToList();
            ViewData["IdentityUserId"] = new SelectList(users, "Id", "Email", technician.UserId);
            return View(technician);
        }

        // GET: Technicians/Delete/5
        public async Task<IActionResult> Delete(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var technician = await _context.Technicians
                .FirstOrDefaultAsync(m => m.UserId == id);
            if (technician == null)
            {
                return NotFound();
            }

            return View(technician);
        }

        // POST: Technicians/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var technician = await _context.Technicians.FindAsync(id);
            if (technician != null)
            {

                var user = await _userManager.FindByIdAsync(technician.UserId);
                if (user != null)
                {

                    await _userManager.RemoveFromRoleAsync(user, "Tech");
                }
                _context.Technicians.Remove(technician);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(TechIndex));
        }

        private bool TechnicianExists(string id)
        {
            return _context.Technicians.Any(e => e.UserId == id);
        }
    }
}
