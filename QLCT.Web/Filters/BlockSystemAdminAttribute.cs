using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Filters
{
    /// <summary>
    /// Bộ lọc bảo vệ cấp Controller (Phần 2 — V3):
    /// Chặn tuyệt đối System Admin (Nhánh Kỹ thuật) truy cập bất kỳ màn hình hoặc hành động nghiệp vụ nào của công ty.
    /// Mọi request từ System Admin vào Controller có gắn [BlockSystemAdmin] sẽ bị đẩy ngay về /Admin/Index?blocked=business.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class BlockSystemAdminAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var user = SessionHelper.GetUser(context.HttpContext.Session);
            if (SessionHelper.IsAdmin(user))
            {
                context.Result = new RedirectToActionResult("Index", "Admin", new { blocked = "business" });
                return;
            }

            base.OnActionExecuting(context);
        }
    }
}
