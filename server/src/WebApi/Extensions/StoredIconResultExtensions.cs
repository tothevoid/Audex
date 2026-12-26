#nullable enable
using Audex.Application.DTO.FileStorage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Audex.WebApi.Extensions
{
    internal static class StoredIconResultExtensions
    {
        public static IActionResult StoredIcon(this ControllerBase controller, FileStreamDto? icon)
        {
            if (icon == null)
            {
                return controller.NotFound();
            }

            var headers = controller.Response.Headers;
            headers.CacheControl = "public, max-age=31536000, immutable";
            headers.Append("Content-Security-Policy", "sandbox");
            return controller.File(icon.Stream, icon.ContentType);
        }
    }
}
