using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using QLCT.Web.Services;

namespace QLCT.Web.Filters
{
    /// <summary>
    /// Phần 4 (V3) — Bộ lọc kiểm soát truy cập cấp Controller/Action khớp 100% với Ma trận 12 Role:
    /// Nếu người dùng cố gõ trực tiếp URL của vai trò / phòng ban khác (hoặc Nhân viên gõ URL chức năng của Trưởng phòng)
    /// -> trả về đúng mã HTTP 403 Forbidden kèm trang AccessDenied403 rõ ràng.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequireRoleKeysAttribute : ActionFilterAttribute
    {
        private readonly HashSet<string> _allowedRoleKeys;

        public RequireRoleKeysAttribute(params string[] allowedRoleKeys)
        {
            _allowedRoleKeys = new HashSet<string>(allowedRoleKeys, StringComparer.OrdinalIgnoreCase);
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var user = SessionHelper.GetUser(context.HttpContext.Session);
            if (user == null)
            {
                context.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            if (SessionHelper.IsAdmin(user))
            {
                context.Result = new RedirectToActionResult("Index", "Admin", new { blocked = "business" });
                return;
            }

            string currentRoleKey = RoleMenuService.GetRoleKey(user);
            if (!_allowedRoleKeys.Contains(currentRoleKey))
            {
                var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), context.ModelState)
                {
                    ["CurrentRoleKey"] = currentRoleKey,
                    ["CurrentRoleLabel"] = RoleMenuService.GetRoleDisplayLabel(user),
                    ["CurrentDepartment"] = RoleMenuService.GetDepartmentDisplay(user),
                    ["RequestedPath"] = context.HttpContext.Request.Path.ToString(),
                    ["AllowedRolesText"] = string.Join(", ", _allowedRoleKeys)
                };

                context.Result = new ViewResult
                {
                    ViewName = "AccessDenied403",
                    StatusCode = StatusCodes.Status403Forbidden,
                    ViewData = viewData
                };
                return;
            }

            base.OnActionExecuting(context);
        }
    }
}
