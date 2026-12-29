using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;

namespace QLCT.API.Helpers
{
    public static class ApiResult
    {
        public static IActionResult Ok<T>(T? data, string message = "Thành công.", object? meta = null)
        {
            return new OkObjectResult(ApiResponseDTO<T>.Ok(data, message, meta));
        }

        public static IActionResult OkMessage(string message, object? meta = null)
        {
            return new OkObjectResult(ApiResponseDTO<object?>.Ok(null, message, meta));
        }

        public static IActionResult BadRequest(
            string message,
            string errorCode = "VALIDATION_ERROR",
            Dictionary<string, string[]>? fieldErrors = null,
            object? data = null,
            object? meta = null)
        {
            return new BadRequestObjectResult(ApiResponseDTO<object?>.Fail(message, errorCode, fieldErrors, data, meta));
        }

        public static IActionResult Unauthorized(
            string message,
            string errorCode = "UNAUTHORIZED",
            object? data = null)
        {
            return new UnauthorizedObjectResult(ApiResponseDTO<object?>.Fail(message, errorCode, null, data));
        }

        public static IActionResult Forbidden(
            string message = "Bạn không có quyền thực hiện thao tác này.",
            string errorCode = "FORBIDDEN")
        {
            return new ObjectResult(ApiResponseDTO<object?>.Fail(message, errorCode))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        public static IActionResult NotFound(
            string message,
            string errorCode = "NOT_FOUND")
        {
            return new NotFoundObjectResult(ApiResponseDTO<object?>.Fail(message, errorCode));
        }

        public static IActionResult Conflict(
            string message,
            string errorCode = "CONFLICT",
            object? data = null,
            object? meta = null)
        {
            return new ConflictObjectResult(ApiResponseDTO<object?>.Fail(message, errorCode, null, data, meta));
        }
    }
}
