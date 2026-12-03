using System.Security.Claims;
using Cinemax.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Cinemax.Controllers
{
    // Lets administrators and the review's author through. It runs as an authorization filter,
    // so people who aren't allowed get a 403 before the form token is even checked.
    [AttributeUsage(AttributeTargets.Method)]
    public class ReviewOwnerOrAdminAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var user = context.HttpContext.User;
            if (user.Identity?.IsAuthenticated != true || user.IsInRole(DatabaseSetup.AdminRole))
            {
                return;
            }
            if (!int.TryParse(context.RouteData.Values["id"]?.ToString(), out var id))
            {
                context.Result = new ForbidResult();
                return;
            }
            var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var review = await db.Reviews.FindAsync(id);
            // A missing review is left to the action, which answers 404.
            if (review == null)
            {
                return;
            }
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (review.UserId == null || review.UserId != userId)
            {
                context.Result = new ForbidResult();
            }
        }

        public static bool CanManage(ClaimsPrincipal user, Models.Review review) =>
            user.IsInRole(DatabaseSetup.AdminRole)
            || (review.UserId != null && review.UserId == user.FindFirstValue(ClaimTypes.NameIdentifier));
    }
}
