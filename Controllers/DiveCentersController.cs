using DiveMarketplace.Services;
using DiveMarketplace.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DiveMarketplace.Controllers;

public class DiveCentersController : Controller
{
    private readonly DiveCenterService _diveCenterService;
    private readonly InstructorService _instructors;
    private readonly ActivityService _activities;
    private readonly PhotoService _photos;

    public DiveCentersController(DiveCenterService diveCenterService, InstructorService instructors, ActivityService activities, PhotoService photos)
    {
        _diveCenterService = diveCenterService;
        _instructors = instructors;
        _activities = activities;
        _photos = photos;
    }

    public async Task<IActionResult> Index(int page = 1)
    {
        if (page < 1 || page > 10000) return BadRequest();
        return View(await _diveCenterService.GetPageAsync(page));
    }

    public async Task<IActionResult> Details(int id)
    {
        var diveCenter = await _diveCenterService.GetByIdAsync(id);

        if (diveCenter is null)
        {
            return NotFound();
        }

        return View(new DiveCenterDetailsViewModel
        {
            Center = diveCenter,
            Photos = await _photos.GetPublicAsync(DiveMarketplace.Models.PhotoTarget.Center, id),
            Instructors = await _instructors.GetPublicAsync(id),
            Activities = await _activities.SearchAsync(new ActivitySearchViewModel(), id, 100)
        });
    }
}
