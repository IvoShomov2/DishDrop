using System.Security.Claims;
using DishDrop.Core.DTOs.Restaurants;
using DishDrop.Core.Services.Restaurants;
using DishDrop.Data;
using DishDrop.Web.Models.Restaurants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DishDrop.Web.Controllers
{
    [Authorize(Roles = RoleNames.Restaurant)]
    [Route("MyRestaurant/Menu")]
    public class RestaurantMenuController : Controller
    {
        private readonly IRestaurantMenuService menuService;

        public RestaurantMenuController(IRestaurantMenuService menuService)
        {
            this.menuService = menuService;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null)
            {
                return Forbid();
            }
            return View(new RestaurantMenuViewModel { Menu = menu });
        }

        [HttpGet("Categories/Create")]
        public async Task<IActionResult> CreateCategory()
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var form = new MenuCategoryFormModel
            {
                RestaurantVersion = menu.RowVersion
            };
            return View("CategoryForm", form);
        }

        [HttpPost("Categories/Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(MenuCategoryFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            form.Name = form.Name?.Trim() ?? "";
            // Revalidate normalized text only; never erase numeric/model-binding errors.
            ModelState.Remove(nameof(form.Name));
            TryValidateModel(form);
            if (ModelState.IsValid)
            {
                var input = new MenuCategoryInputDto
                {
                    Name = form.Name,
                    DisplayOrder = form.DisplayOrder,
                    IsActive = form.IsActive
                };
                var result = await menuService.CreateCategoryAsync(ownerId, form.RestaurantVersion, input);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Категорията е запазена.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            return View("CategoryForm", form);
        }

        [HttpGet("Categories/{id:int}/Edit")]
        public async Task<IActionResult> EditCategory(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var category = menu.Categories.SingleOrDefault(category => category.Id == id);
            if (category == null)
            {
                return NotFound();
            }
            var form = new MenuCategoryFormModel
            {
                RestaurantVersion = menu.RowVersion,
                Name = category.Name,
                DisplayOrder = category.DisplayOrder,
                IsActive = category.IsActive
            };
            return View("CategoryForm", form);
        }

        [HttpPost("Categories/{id:int}/Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, MenuCategoryFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var category = menu.Categories.SingleOrDefault(category => category.Id == id);
            if (category == null)
            {
                return NotFound();
            }
            form.Name = form.Name?.Trim() ?? "";
            // Revalidate normalized text only; never erase numeric/model-binding errors.
            ModelState.Remove(nameof(form.Name));
            TryValidateModel(form);
            if (ModelState.IsValid)
            {
                var input = new MenuCategoryInputDto
                {
                    Name = form.Name,
                    DisplayOrder = form.DisplayOrder,
                    IsActive = form.IsActive
                };
                var result = await menuService.EditCategoryAsync(ownerId, id, form.RestaurantVersion, input);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Категорията е запазена.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            return View("CategoryForm", form);
        }

        [HttpGet("Dishes/{id:int}")]
        public async Task<IActionResult> DishDetails(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            return View(new RestaurantMenuViewModel { Menu = menu, Dish = dish });
        }

        [HttpGet("Dishes/Create")]
        public async Task<IActionResult> CreateDish()
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var form = new DishFormModel();
            PopulateCategories(form, menu);
            return View("DishForm", form);
        }

        [HttpPost("Dishes/Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDish(DishFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            form.Name = form.Name?.Trim() ?? "";
            form.Description = form.Description?.Trim() ?? "";
            form.PortionText = form.PortionText?.Trim() ?? "";
            form.ImageUrl = form.ImageUrl?.Trim();
            ModelState.Remove(nameof(form.Name));
            ModelState.Remove(nameof(form.Description));
            ModelState.Remove(nameof(form.PortionText));
            ModelState.Remove(nameof(form.ImageUrl));
            TryValidateModel(form);
            if (form.Price.HasValue && decimal.Round(form.Price.Value, 2) != form.Price.Value)
            {
                ModelState.AddModelError(nameof(form.Price), "Цената може да има най-много два знака след десетичната запетая.");
            }
            if (!string.IsNullOrWhiteSpace(form.ImageUrl)
                && (!Uri.TryCreate(form.ImageUrl, UriKind.Absolute, out var image)
                    || (image.Scheme != Uri.UriSchemeHttps && image.Scheme != Uri.UriSchemeHttp)))
            {
                ModelState.AddModelError(nameof(form.ImageUrl), "Въведете валиден HTTP/HTTPS адрес.");
            }
            if (!menu.Categories.Any(category => category.Id == form.MenuCategoryId))
            {
                ModelState.AddModelError(nameof(form.MenuCategoryId), "Изберете категория от своя ресторант.");
            }
            if (ModelState.IsValid)
            {
                var input = new DishInputDto
                {
                    MenuCategoryId = form.MenuCategoryId,
                    Name = form.Name,
                    Description = form.Description,
                    PortionText = form.PortionText,
                    Price = form.Price,
                    ImageUrl = form.ImageUrl,
                    DisplayOrder = form.DisplayOrder,
                    IsActive = form.IsActive,
                    IsAvailable = form.IsAvailable
                };
                var result = await menuService.CreateDishAsync(ownerId, input);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Ястието е запазено.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            PopulateCategories(form, menu);
            return View("DishForm", form);
        }

        [HttpGet("Dishes/{id:int}/Edit")]
        public async Task<IActionResult> EditDish(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            var form = new DishFormModel
            {
                RowVersion = dish.RowVersion,
                MenuCategoryId = dish.MenuCategoryId,
                Name = dish.Name,
                Description = dish.Description,
                PortionText = dish.PortionText,
                Price = dish.Price,
                ImageUrl = dish.ImageUrl,
                DisplayOrder = dish.DisplayOrder,
                IsActive = dish.IsActive,
                IsAvailable = dish.IsAvailable
            };
            PopulateCategories(form, menu);
            return View("DishForm", form);
        }

        [HttpPost("Dishes/{id:int}/Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDish(int id, DishFormModel form)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            form.Name = form.Name?.Trim() ?? "";
            form.Description = form.Description?.Trim() ?? "";
            form.PortionText = form.PortionText?.Trim() ?? "";
            form.ImageUrl = form.ImageUrl?.Trim();
            ModelState.Remove(nameof(form.Name));
            ModelState.Remove(nameof(form.Description));
            ModelState.Remove(nameof(form.PortionText));
            ModelState.Remove(nameof(form.ImageUrl));
            TryValidateModel(form);
            if (form.Price.HasValue && decimal.Round(form.Price.Value, 2) != form.Price.Value)
            {
                ModelState.AddModelError(nameof(form.Price), "Цената може да има най-много два знака след десетичната запетая.");
            }
            if (!string.IsNullOrWhiteSpace(form.ImageUrl)
                && (!Uri.TryCreate(form.ImageUrl, UriKind.Absolute, out var image)
                    || (image.Scheme != Uri.UriSchemeHttps && image.Scheme != Uri.UriSchemeHttp)))
            {
                ModelState.AddModelError(nameof(form.ImageUrl), "Въведете валиден HTTP/HTTPS адрес.");
            }
            if (!menu.Categories.Any(category => category.Id == form.MenuCategoryId))
            {
                ModelState.AddModelError(nameof(form.MenuCategoryId), "Изберете категория от своя ресторант.");
            }
            if (ModelState.IsValid)
            {
                var input = new DishInputDto
                {
                    MenuCategoryId = form.MenuCategoryId,
                    Name = form.Name,
                    Description = form.Description,
                    PortionText = form.PortionText,
                    Price = form.Price,
                    ImageUrl = form.ImageUrl,
                    DisplayOrder = form.DisplayOrder,
                    IsActive = form.IsActive,
                    IsAvailable = form.IsAvailable
                };
                var result = await menuService.EditDishAsync(ownerId, id, form.RowVersion ?? "", input);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Ястието е запазено.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            PopulateCategories(form, menu);
            return View("DishForm", form);
        }

        [HttpGet("Categories/{id:int}/Delete")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var category = menu.Categories.SingleOrDefault(category => category.Id == id);
            if (category == null)
            {
                return NotFound();
            }
            return View("Confirmation", new RestaurantMenuViewModel
            {
                Menu = menu,
                Category = category,
                ConfirmationAction = nameof(DeleteCategory)
            });
        }

        [HttpPost("Categories/{id:int}/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id, string rowVersion)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var category = menu.Categories.SingleOrDefault(category => category.Id == id);
            if (category == null)
            {
                return NotFound();
            }
            if (string.IsNullOrEmpty(rowVersion))
            {
                ModelState.AddModelError("", "Презаредете страницата и опитайте отново.");
            }
            if (ModelState.IsValid)
            {
                var result = await menuService.DeleteCategoryAsync(ownerId, id, rowVersion);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Категорията е изтрита.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            return View("Confirmation", new RestaurantMenuViewModel
            {
                Menu = menu,
                Category = category,
                ConfirmationAction = nameof(DeleteCategory)
            });
        }

        [HttpGet("Dishes/{id:int}/Delete")]
        public async Task<IActionResult> DeleteDish(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            return View("Confirmation", new RestaurantMenuViewModel
            {
                Menu = menu,
                Dish = dish,
                ConfirmationAction = nameof(DeleteDish)
            });
        }

        [HttpPost("Dishes/{id:int}/Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDish(int id, string rowVersion)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            if (string.IsNullOrEmpty(rowVersion))
            {
                ModelState.AddModelError("", "Презаредете страницата и опитайте отново.");
            }
            if (ModelState.IsValid)
            {
                var result = await menuService.DeleteDishAsync(ownerId, id, rowVersion);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Действието е изпълнено. Поръчваните ястия се деактивират, а свободните от връзки се изтриват.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            return View("Confirmation", new RestaurantMenuViewModel
            {
                Menu = menu,
                Dish = dish,
                ConfirmationAction = nameof(DeleteDish)
            });
        }

        [HttpGet("Dishes/{id:int}/Deactivate")]
        public async Task<IActionResult> DeactivateDish(int id)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            return View("Confirmation", new RestaurantMenuViewModel
            {
                Menu = menu,
                Dish = dish,
                ConfirmationAction = nameof(DeactivateDish)
            });
        }

        [HttpPost("Dishes/{id:int}/Deactivate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateDish(int id, string rowVersion)
        {
            var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (ownerId == null)
            {
                return Challenge();
            }
            var menu = await menuService.GetMenuAsync(ownerId);
            if (menu == null || !menu.CanEdit)
            {
                return Forbid();
            }
            var dish = FindDish(menu, id);
            if (dish == null)
            {
                return NotFound();
            }
            if (string.IsNullOrEmpty(rowVersion))
            {
                ModelState.AddModelError("", "Презаредете страницата и опитайте отново.");
            }
            if (ModelState.IsValid)
            {
                var result = await menuService.DeactivateDishAsync(ownerId, id, rowVersion);
                if (result.Succeeded)
                {
                    TempData["MenuSuccess"] = "Ястието е деактивирано.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", result.Error!);
            }
            return View("Confirmation", new RestaurantMenuViewModel
            {
                Menu = menu,
                Dish = dish,
                ConfirmationAction = nameof(DeactivateDish)
            });
        }

        private static DishDetailsDto? FindDish(RestaurantMenuDto menu, int id)
        {
            foreach (var category in menu.Categories)
            {
                foreach (var dish in category.Dishes)
                {
                    if (dish.Id == id)
                    {
                        return dish;
                    }
                }
            }
            return null;
        }

        private static void PopulateCategories(DishFormModel form, RestaurantMenuDto menu)
        {
            form.Categories.Clear();
            foreach (var category in menu.Categories)
            {
                form.Categories.Add(new SelectListItem(category.Name + (category.IsActive ? "" : " (неактивна)"), category.Id.ToString()));
            }
        }
    }
}
