using System.Security.Claims;
using DishDrop.Core.Services.Accounts;
using DishDrop.Core.Services.Catalog;
using DishDrop.Web.Models.Catalog;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace DishDrop.Web.Services
{
    public class BrowsingLocationService
    {
        private const string StreetKey = "Browsing.Street";
        private const string DistrictKey = "Browsing.District";
        private const string SavedAddressKey = "Browsing.SavedAddressId";
        private const string UserKey = "Browsing.User";
        private readonly IPublicCatalogService catalog;
        private readonly ICustomerAddressService addresses;

        public BrowsingLocationService(IPublicCatalogService catalog, ICustomerAddressService addresses)
        {
            this.catalog = catalog;
            this.addresses = addresses;
        }

        public async Task<BrowsingLocationViewModel?> GetAsync(HttpContext context, ITempDataDictionary tempData)
        {
            await context.Session.LoadAsync();
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var selectedUser = context.Session.GetString(UserKey) ?? "";
            if (selectedUser != (userId ?? ""))
            {
                ClearBrowsingLocation(context);
                return null;
            }
            var savedId = context.Session.GetInt32(SavedAddressKey);
            if (savedId.HasValue)
            {
                var saved = userId == null ? null : await addresses.GetAddressAsync(userId, savedId.Value);
                if (saved == null || !saved.IsDistrictActive)
                {
                    tempData["LocationMessage"] = "Your saved delivery address is no longer available. Choose another address.";
                    ClearBrowsingLocation(context);
                    return null;
                }
                // Re-read the owned address so edits in another request/browser cannot leave a stale location.
                context.Session.SetString(StreetKey, saved.StreetAddress);
                context.Session.SetInt32(DistrictKey, saved.DeliveryAreaId);
            }
            var street = context.Session.GetString(StreetKey);
            var districtId = context.Session.GetInt32(DistrictKey);
            if (street == null || street != street.Trim() || street.Length < 5 || street.Length > 200 || !districtId.HasValue)
            {
                ClearBrowsingLocation(context);
                return null;
            }
            var district = await catalog.GetActiveDistrictAsync(districtId.Value);
            if (district == null)
            {
                tempData["LocationMessage"] = "Your selected district is no longer active. Choose another district.";
                ClearBrowsingLocation(context);
                return null;
            }
            return new BrowsingLocationViewModel
            {
                StreetAddress = street,
                DistrictId = district.Id,
                DistrictName = district.Name
            };
        }

        private static void ClearBrowsingLocation(HttpContext context)
        {
            context.Session.Remove(StreetKey);
            context.Session.Remove(DistrictKey);
            context.Session.Remove(SavedAddressKey);
            context.Session.Remove(UserKey);
        }
    }
}
