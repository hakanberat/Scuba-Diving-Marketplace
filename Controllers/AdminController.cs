using System.Security.Claims;
using System.Globalization;
using DiveMarketplace.Services;
using DiveMarketplace.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
namespace DiveMarketplace.Controllers;
[Authorize(Roles="Admin")]
public class AdminController(AdminService admin,AppUserService users,ActivityCategoryService categories,CenterAccessService access,CenterApplicationService applications,SecurityAuditService audit) : Controller
{
 private int UserId=>User.GetRequiredUserId();
 public async Task<IActionResult> Index() => View(await admin.GetOverviewAsync());
 public async Task<IActionResult> Centers() => View(await admin.GetCentersAsync());
 public async Task<IActionResult> Applications() => View(await applications.GetAllAsync());
 [HttpGet] public async Task<IActionResult> Application(int id)
 {
  var model=await applications.GetAsync(id);
  return model is null ? NotFound() : View(model);
 }
 [HttpPost] public async Task<IActionResult> ReviewApplication(int id,bool approve,string? notes,CancellationToken cancellationToken)
 {
  if(notes?.Length>2000 || !ModelState.IsValid) return BadRequest();
  if(!await applications.ReviewAsync(id,approve,notes,UserId))
   return BadRequest("This application is no longer pending or its account is inactive.");
  await audit.RecordAsync(UserId,approve?"ApplicationApproved":"ApplicationRejected","DiveCenterApplication",id.ToString(CultureInfo.InvariantCulture),cancellationToken:cancellationToken);
  TempData["Success"]=approve?"Application approved. The owner can now manage their center.":"Application rejected.";
  return RedirectToAction(nameof(Application),new {id});
 }
 [HttpPost] public async Task<IActionResult> SetCenterActive(int id,bool active,CancellationToken cancellationToken)
 {
  if(!await admin.SetCenterActiveAsync(id,active)) return NotFound();
  await audit.RecordAsync(UserId,active?"CenterActivated":"CenterDeactivated","DiveCenter",id.ToString(CultureInfo.InvariantCulture),cancellationToken:cancellationToken);
  return RedirectToAction(nameof(Centers));
 }
 public async Task<IActionResult> Owners() { ViewData["Owners"]=true; return View("Users",(await users.GetAllAsync()).Where(x=>x.Role=="DiveCenter").ToList()); }
 public async Task<IActionResult> Users() => View(await users.GetAllAsync());
 [HttpGet] public async Task<IActionResult> EditUser(int id)
 {
  var user=await users.GetByIdAsync(id); if(user is null) return NotFound();
  return View(new UserEditViewModel {Id=id,Name=user.Email,Role=user.Role,IsActive=user.IsActive});
 }
 [HttpPost] public async Task<IActionResult> EditUser(int id,UserEditViewModel model,CancellationToken cancellationToken)
 {
  if(id!=model.Id) return BadRequest();
  if(!ModelState.IsValid) return View(model);
  if(!await users.UpdateAsync(model,UserId,cancellationToken)) { ModelState.AddModelError("","You cannot modify your own admin role or activation status.");return View(model); }
  await audit.RecordAsync(UserId,"UserAccessChanged","AppUser",model.Id.ToString(CultureInfo.InvariantCulture),cancellationToken:cancellationToken);
  return RedirectToAction(nameof(Users));
 }
 public async Task<IActionResult> Categories() => View(await categories.GetAllAsync(true));
 [HttpGet] public async Task<IActionResult> EditCategory(int id=0)
 {
  var model=id==0 ? new CategoryEditViewModel() : await categories.GetAsync(id);
  return model is null ? NotFound() : View(model);
 }
 [HttpPost] public async Task<IActionResult> EditCategory(int id,CategoryEditViewModel model,CancellationToken cancellationToken)
 {
  if(id!=model.Id) return BadRequest();
  if(!ModelState.IsValid) return View(model);
  if(id!=0 && await categories.GetAsync(id) is null) return NotFound();
  try { await categories.SaveAsync(model); }
  catch(SqlException ex) when(ex.Number is 2601 or 2627) { ModelState.AddModelError(nameof(model.Slug),"This slug already exists.");return View(model); }
  await audit.RecordAsync(UserId,"ActivityCategorySaved","ActivityCategory",model.Id==0?model.Slug:model.Id.ToString(CultureInfo.InvariantCulture),cancellationToken:cancellationToken);
  return RedirectToAction(nameof(Categories));
 }
 [HttpGet] public async Task<IActionResult> AssignCenterUser()
 {
  var model=new CenterUserViewModel(); await PopulateAsync(model);return View(model);
 }
 [HttpPost] public async Task<IActionResult> AssignCenterUser(CenterUserViewModel model,CancellationToken cancellationToken)
 {
  if(ModelState.IsValid && await access.AssignAsync(model)) { await audit.RecordAsync(UserId,"CenterAccessAssigned","DiveCenter",model.DiveCenterId.ToString(CultureInfo.InvariantCulture),cancellationToken:cancellationToken);TempData["Success"]="Dive center access assigned.";return RedirectToAction(nameof(Centers)); }
  ModelState.AddModelError("","Select an active DiveCenter user and a valid dive center.");await PopulateAsync(model);return View(model);
 }
 private async Task PopulateAsync(CenterUserViewModel model)
 {
  model.Centers=await admin.GetCentersAsync();model.Users=(await users.GetAllAsync()).Where(x=>x.Role=="DiveCenter" && x.IsActive).ToList();
 }
}
