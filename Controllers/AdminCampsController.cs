using CampRegistration.Data;
using CampRegistration.Models;
using CampRegistration.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Controllers;
[Authorize(Roles = "Admin")]
public class AdminCampsController(CampDbContext db) : Controller
{
    public async Task<IActionResult> Index(string status = "all")
    {
        ViewBag.Status = status;
        var q = db.Camps.AsNoTracking().Include(x => x.Sessions).AsQueryable();
        if (status == "published") q = q.Where(x => x.IsPublished);
        if (status == "archived") q = q.Where(x => !x.IsPublished);
        return View(await q.OrderByDescending(x => x.CampId).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var camp = await db.Camps.AsNoTracking().Include(x => x.Sessions).ThenInclude(x => x.Registrations).SingleOrDefaultAsync(x => x.CampId == id);
        return camp is null ? NotFound() : View(camp);
    }
    [HttpGet] public IActionResult Create() => View(new CampInput());
    [HttpPost] public async Task<IActionResult> Create(CampInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var camp = new Camp { Name = input.Name.Trim(), Location = input.Location.Trim(), Description = input.Description.Trim(), IsPublished = input.IsPublished };
        db.Camps.Add(camp); await db.SaveChangesAsync();
        TempData["Success"] = "已新增營隊資料。";
        return RedirectToAction(nameof(Details), new { id = camp.CampId });
    }
    [HttpGet] public async Task<IActionResult> Edit(int id)
    {
        var camp = await db.Camps.FindAsync(id);
        if (camp is null) return NotFound();
        return View(new CampInput { Name = camp.Name, Location = camp.Location, Description = camp.Description, IsPublished = camp.IsPublished, Version = camp.Version });
    }
    [HttpPost] public async Task<IActionResult> Edit(int id, CampInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var camp = await db.Camps.FindAsync(id);
        if (camp is null) return NotFound();
        db.Entry(camp).Property(x => x.Version).OriginalValue = input.Version;
        camp.Name = input.Name.Trim(); camp.Location = input.Location.Trim(); camp.Description = input.Description.Trim(); camp.IsPublished = input.IsPublished; camp.Version = input.Version + 1;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { Response.StatusCode = 409; ModelState.AddModelError("", "資料已由其他操作更新，請返回列表重新開啟後編輯。"); return View(input); }
        TempData["Success"] = "已儲存營隊修改。";
        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpGet] public async Task<IActionResult> Archive(int id)
    {
        var camp = await db.Camps.AsNoTracking().Include(x => x.Sessions).SingleOrDefaultAsync(x => x.CampId == id);
        return camp is null ? NotFound() : View(camp);
    }
    [HttpPost, ActionName("Archive")] public async Task<IActionResult> ArchiveConfirmed(int id, int version)
    {
        var camp = await db.Camps.FindAsync(id);
        if (camp is null) return NotFound();
        if (camp.Version != version) return Conflict("資料已更新，請回到列表重新操作。");
        if (!camp.IsPublished) { TempData["Success"] = "此營隊已下架，歷史資料仍保留。"; return RedirectToAction(nameof(Index)); }
        camp.IsPublished = false; camp.Version++;
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Conflict("資料已更新，請重新操作。"); }
        TempData["Success"] = "已下架營隊；場次及歷史報名紀錄保留。";
        return RedirectToAction(nameof(Index), new { status = "archived" });
    }
}
