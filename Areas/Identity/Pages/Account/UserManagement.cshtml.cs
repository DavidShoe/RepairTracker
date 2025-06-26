using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RepairTracker.Areas.Identity.Data;
using RepairTracker.DBModels;


public class UserManagementModel : PageModel
{
    private readonly UserManager<RepairTrackerUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UserManagementModel(UserManager<RepairTrackerUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }
    public List<RepairTrackerUser> Users { get; set; } = new();
    public List<IdentityRole> AllRoles { get; set; } = new();

    public void T()
    {
        foreach (var role in AllRoles)
        {
            string roleName = role.Name ?? string.Empty;
        }
    }

    public async Task OnGetAsync()
    {
        Users = await _userManager.Users.ToListAsync();
        AllRoles = await _roleManager.Roles.ToListAsync();
    }

    public async Task<IActionResult> OnPostExpirePasswordAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null)
        {
            // TODO: Add logic to expire password, need to add a force new password column to user and handle appropriately
//            await _userManager.ResetPasswordAsync(user);
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateRolesAsync(string userId, List<string> selectedRoles)
    {
        // Get the current session user
        RepairTrackerUser? currentUser = await _userManager.GetUserAsync(User);
        if (currentUser is null)
        {
            // Something is very wrong
            Console.WriteLine($"Current user doesn't exist?!?!?");
            return RedirectToPage();
        }

        string? currentUserId = _userManager.GetUserId(User);
        bool isCurrentUserAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            var allRoles = _roleManager.Roles.Select(r => r.Name).ToList();

            // Add new roles
            var rolesToAdd = selectedRoles.Except(currentRoles).ToList();
            if (rolesToAdd.Any())
                await _userManager.AddToRolesAsync(user, rolesToAdd);

            // Remove unchecked roles
            List<string?> rolesNamesToRemove = allRoles.Except(selectedRoles).Intersect(currentRoles).ToList();
            List<string> rolesToRemove = new List<string>();
            foreach (var roleName in rolesNamesToRemove)
            {
                if (roleName is not null) // Ensure roleName is not null, if it is????
                {
                    rolesToRemove.Add(roleName);
                }
            }

            // Special case
            // The current user can't remove them self from the admin role if they are already an admin.  Keeps us from possibly ending up with a no admin state.
            // If the current user is the same as the user being modified and is an admin
            if (currentUserId == userId && isCurrentUserAdmin)
            {
                rolesToRemove.Remove("Admin");
            }

            if (rolesToRemove.Any())
                await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

        }
        return RedirectToPage();
    }
}
