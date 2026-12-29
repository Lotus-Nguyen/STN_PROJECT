namespace QLCT.DTO
{
    /// <summary>
    /// Chuẩn hóa format JSON Response thống nhất cho toàn bộ API (Mục 1.2):
    /// { data, meta, errorCode, message, fieldErrors }
    /// </summary>
    public class ApiResponseDTO<T>
    {
        public T? Data { get; set; }
        public object? Meta { get; set; }
        public string? ErrorCode { get; set; }
        public string Message { get; set; } = string.Empty;
        public Dictionary<string, string[]>? FieldErrors { get; set; }

        public static ApiResponseDTO<T> Ok(T? data, string message = "Thành công.", object? meta = null)
        {
            return new ApiResponseDTO<T>
            {
                Data = data,
                Meta = meta,
                ErrorCode = null,
                Message = message,
                FieldErrors = null
            };
        }

        public static ApiResponseDTO<T> Fail(
            string message,
            string errorCode,
            Dictionary<string, string[]>? fieldErrors = null,
            T? data = default,
            object? meta = null)
        {
            return new ApiResponseDTO<T>
            {
                Data = data,
                Meta = meta,
                ErrorCode = errorCode,
                Message = message,
                FieldErrors = fieldErrors
            };
        }
    }
}
