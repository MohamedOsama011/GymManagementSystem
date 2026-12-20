using GymSystem.BLL.Services.Interfaces;
using GymSystem.Models.DTOs;
using GymSystem.Web.Infrastructure.Photos;
using GymSystem.Web.ViewModels.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GymSystem.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MembersController : Controller
    {
        private readonly IMemberService _memberService;
        private readonly ITrainerService _trainerService;
        private readonly IPhotoService _photoService;
        private const string MemberPhotosFolder = "images/members";

        public MembersController(
            IMemberService memberService,
            ITrainerService trainerService,
            IPhotoService photoService)
        {
            _memberService = memberService;
            _trainerService = trainerService;
            _photoService = photoService;
        }

        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            const int pageSize = 8;

            var result = await _memberService.GetAllAsync(search, page, pageSize);

            var viewModel = new MemberListPageViewModel
            {
                Search = search,
                Page = result.Page,
                TotalPages = result.TotalPages,
                TotalCount = result.TotalCount,
                Members = result.Items.Select(m => new MemberListViewModel
                {
                    Id = m.Id,
                    FullName = m.FullName,
                    Email = m.Email,
                    Phone = string.IsNullOrWhiteSpace(m.Phone) ? "N/A" : m.Phone,
                    PhotoPath = m.PhotoPath,
                    TrainerName = m.TrainerName,
                    ActivePlanName = m.ActivePlanName,
                    SubscriptionStatus = m.SubscriptionStatus
                }).ToList()
            };
            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new MemberFormViewModel();
            await PopulateTrainersDropDownList(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MemberFormViewModel model)
        {
            await ValidateMemberAsync(model);

            string? photoPath = null;
            string? savedPhotoPath = null;
            if (model.Photo != null && model.Photo.Length > 0)
            {
                try
                {
                    var relativePath = await _photoService.SaveAsync(model.Photo, MemberPhotosFolder);
                    photoPath = $"~/{relativePath.Replace("\\", "/").TrimStart('/')}";
                    savedPhotoPath = photoPath;
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(nameof(model.Photo), ex.Message);
                }
            }

            if (!ModelState.IsValid)
            {
                // Do not leave an uploaded file behind when the request is rejected.
                _photoService.Delete(NormalizeRelativePath(savedPhotoPath));
                await PopulateTrainersDropDownList(model);
                return View(model);
            }

            var createDto = new MemberCreateDTO
            {
                FullName = model.FullName,
                Email = model.Email,
                Phone = model.Phone,
                DateOfBirth = model.DateOfBirth!.Value,
                PhotoPath = photoPath,
                TrainerId = model.TrainerId
            };

            await _memberService.CreateAsync(createDto);
            TempData["Success"] = $"Member '{model.FullName}' created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var memberDto = await _memberService.GetByIdAsync(id);
            if (memberDto == null) return NotFound();

            var viewModel = new MemberFormViewModel
            {
                Id = memberDto.Id,
                FullName = memberDto.FullName,
                Email = memberDto.Email,
                Phone = memberDto.Phone,
                DateOfBirth = memberDto.DateOfBirth,
                ExistingPhotoPath = memberDto.PhotoPath,
                TrainerId = memberDto.TrainerId
            };

            await PopulateTrainersDropDownList(viewModel);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MemberFormViewModel model)
        {
            await ValidateMemberAsync(model);

            var photoPath = model.ExistingPhotoPath;
            string? savedPhotoPath = null;
            if (model.Photo != null && model.Photo.Length > 0)
            {
                try
                {
                    var relativePath = await _photoService.SaveAsync(model.Photo, MemberPhotosFolder);
                    photoPath = $"~/{relativePath.Replace("\\", "/").TrimStart('/')}";
                    savedPhotoPath = photoPath;
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError(nameof(model.Photo), ex.Message);
                }
            }

            if (!ModelState.IsValid)
            {
                _photoService.Delete(NormalizeRelativePath(savedPhotoPath));
                await PopulateTrainersDropDownList(model);
                return View(model);
            }

            var updateDto = new MemberUpdateDTO
            {
                Id = model.Id,
                FullName = model.FullName,
                Email = model.Email,
                Phone = model.Phone,
                DateOfBirth = model.DateOfBirth!.Value,
                PhotoPath = photoPath,
                TrainerId = model.TrainerId
            };

            await _memberService.UpdateAsync(updateDto);
            TempData["Success"] = $"Member '{model.FullName}' updated.";

            if (savedPhotoPath != null)
            {
                _photoService.Delete(NormalizeRelativePath(model.ExistingPhotoPath));
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var memberDto = await _memberService.GetByIdAsync(id);
            if (memberDto == null)
            {
                return NotFound();
            }

            await _memberService.DeleteAsync(id);
            _photoService.Delete(NormalizeRelativePath(memberDto.PhotoPath));
            TempData["Success"] = $"Member '{memberDto.FullName}' deleted.";

            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateMemberAsync(MemberFormViewModel model)
        {
            if (model.DateOfBirth.HasValue && model.DateOfBirth.Value.Date > DateTime.Today)
            {
                ModelState.AddModelError(nameof(model.DateOfBirth), "Date of birth cannot be in the future.");
            }

            if (!string.IsNullOrWhiteSpace(model.Email)
                && await _memberService.EmailExistsAsync(model.Email, model.Id > 0 ? model.Id : null))
            {
                ModelState.AddModelError(nameof(model.Email), "A member with this email already exists.");
            }
        }

        private async Task PopulateTrainersDropDownList(MemberFormViewModel model)
        {
            var trainers = await _trainerService.GetAllAsync();
            model.Trainers = trainers.Select(t => new SelectListItem
            {
                Text = t.FullName,
                Value = t.Id.ToString()
            });
        }

        private static string? NormalizeRelativePath(string? storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath))
            {
                return null;
            }

            return storedPath
                .Replace("\\", "/")
                .TrimStart('~', '/');
        }
    }
}
