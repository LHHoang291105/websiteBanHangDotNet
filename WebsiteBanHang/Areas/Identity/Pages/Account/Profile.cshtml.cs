using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebsiteBanHang.Models;

namespace WebsiteBanHang.Areas.Identity.Pages.Account
{
    [Authorize]
    public class ProfileModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string Email { get; set; } = string.Empty;

        [TempData]
        public string? StatusMessage { get; set; }

        public class InputModel
        {
            [Display(Name = "Họ và tên")]
            [StringLength(100)]
            public string? FullName { get; set; }

            [Display(Name = "Số điện thoại")]
            [Phone]
            public string? PhoneNumber { get; set; }

            [Display(Name = "Địa chỉ")]
            [StringLength(200)]
            public string? Address { get; set; }

            [Display(Name = "Tuổi")]
            [Range(1, 120, ErrorMessage = "Tuổi phải nằm trong khoảng từ 1 đến 120.")]
            public int? Age { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Không tìm thấy người dùng hiện tại.");
            }

            await LoadAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Không tìm thấy người dùng hiện tại.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAsync(user);
                return Page();
            }

            user.FullName = Input.FullName?.Trim();
            user.Address = Input.Address?.Trim();
            user.Age = Input.Age;

            var currentPhoneNumber = await _userManager.GetPhoneNumberAsync(user);
            var nextPhoneNumber = Input.PhoneNumber?.Trim();
            if (currentPhoneNumber != nextPhoneNumber)
            {
                var phoneResult = await _userManager.SetPhoneNumberAsync(user, nextPhoneNumber);
                if (!phoneResult.Succeeded)
                {
                    foreach (var error in phoneResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }

                    await LoadAsync(user);
                    return Page();
                }
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                await LoadAsync(user);
                return Page();
            }

            await _signInManager.RefreshSignInAsync(user);
            StatusMessage = "Thông tin hồ sơ đã được cập nhật.";

            return RedirectToPage();
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            Email = user.Email ?? string.Empty;
            Input = new InputModel
            {
                FullName = user.FullName,
                PhoneNumber = await _userManager.GetPhoneNumberAsync(user),
                Address = user.Address,
                Age = user.Age
            };
        }
    }
}
