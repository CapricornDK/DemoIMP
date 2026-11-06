using LoginPanel.Data;
using LoginPanel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginPanel.Controllers;

[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminController(UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Users()
    {
        var adminIds = (await userManager.GetUsersInRoleAsync(DbSeeder.AdminRole))
            .Select(u => u.Id).ToHashSet();

        var users = await userManager.Users
            .OrderBy(u => u.CreatedAt)
            .Select(u => new UserListItemViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync();

        foreach (var u in users) u.IsAdmin = adminIds.Contains(u.Id);
        return View(users);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAdmin(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot change your own admin role.";
            return RedirectToAction(nameof(Users));
        }

        if (await userManager.IsInRoleAsync(user, DbSeeder.AdminRole))
            await userManager.RemoveFromRoleAsync(user, DbSeeder.AdminRole);
        else
            await userManager.AddToRoleAsync(user, DbSeeder.AdminRole);

        TempData["Success"] = $"Updated role for {user.Email}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Users));
        }

        await userManager.DeleteAsync(user);
        TempData["Success"] = $"Deleted {user.Email}.";
        return RedirectToAction(nameof(Users));
    }
}
