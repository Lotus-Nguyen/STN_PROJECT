using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    /// <summary>
    /// Phần 5 (Phòng Đấu thầu — PDT): Quản lý Hồ sơ đấu thầu & đóng gói chuyển sang Hồ sơ thi công.
    /// Phòng Kế toán (PKT) & Phòng Thi công (PTC) xem đối soát / theo dõi gói thầu đã bàn giao.
    /// </summary>
    [BlockSystemAdmin]
    [RequireRoleKeys("GIAM_DOC", "TP_DAUTHAU", "NV_DAUTHAU", "TP_THICONG", "TP_KETOAN", "NV_KETOAN")]
    public class DauThauController : Controller
    {
        private readonly ApiService _api;

        public DauThauController(ApiService api)
        {
            _api = api;
        }

        private async Task<(NguoiDungResponseDTO? User, IActionResult? Redirect)> KiemTraTruyCapAsync(bool yeuCauQuyenGhi = false)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return (null, RedirectToAction("Login", "Account"));
            if (SessionHelper.IsAdmin(user)) return (null, RedirectToAction("Index", "Admin", new { blocked = "business" }));

            if (SessionHelper.IsUser(user))
            {
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return (null, RedirectToAction("Index", "DuAnCuaToi"));
            }

            bool coQuyenGhi = SessionHelper.IsGiamDoc(user) || SessionHelper.IsDepartment(user, "PDT");
            bool coQuyenXem = coQuyenGhi || SessionHelper.IsDepartment(user, "PKT") || SessionHelper.IsDepartment(user, "PTC");

            if (yeuCauQuyenGhi && !coQuyenGhi)
            {
                TempData["Error"] = "Chỉ Giám đốc hoặc Phòng Đấu thầu (PDT) mới có quyền thêm, sửa hoặc đóng gói hồ sơ đấu thầu.";
                return (null, RedirectToAction(nameof(Index)));
            }

            if (!coQuyenXem)
            {
                TempData["Error"] = "Phòng ban hiện tại không thuộc phạm vi xem Hồ sơ đấu thầu (chỉ Giám đốc, PDT, PKT đối soát và PTC).";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? trangThai = null, string? tuKhoa = null)
        {
            var (user, redirect) = await KiemTraTruyCapAsync(yeuCauQuyenGhi: false);
            if (redirect != null || user == null) return redirect!;

            var qs = new List<string>();
            if (!string.IsNullOrWhiteSpace(trangThai)) qs.Add($"trangThai={Uri.EscapeDataString(trangThai.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuKhoa)) qs.Add($"tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}");
            string endpoint = qs.Count > 0 ? $"api/DauThau?{string.Join("&", qs)}" : "api/DauThau";

            var res = await _api.GetAsync<List<HoSoDauThauDTO>>(endpoint);
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            bool coQuyenGhi = SessionHelper.IsGiamDoc(user) || SessionHelper.IsDepartment(user, "PDT");
            bool coQuyenDongGoi = SessionHelper.IsGiamDoc(user) || (SessionHelper.IsManager(user) && SessionHelper.IsDepartment(user, "PDT"));
            ViewBag.CoQuyenGhi = coQuyenGhi;
            ViewBag.CoQuyenDongGoi = coQuyenDongGoi;
            ViewBag.TrangThai = trangThai;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.CurrentUser = user;

            // Tải danh sách Trưởng phòng Thi công (PTC) để chọn người phụ trách khi đóng gói bàn giao công trình
            if (coQuyenDongGoi)
            {
                var ndRes = await _api.GetAsync<List<NguoiDungResponseDTO>>("api/NguoiDung/truong-phong-thi-cong");
                ViewBag.DanhSachManager = ndRes.DuLieu ?? new List<NguoiDungResponseDTO>();
            }

            return View(res.DuLieu ?? new List<HoSoDauThauDTO>());
        }

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_DAUTHAU", "NV_DAUTHAU")]
        public async Task<IActionResult> Create()
        {
            var (_, redirect) = await KiemTraTruyCapAsync(yeuCauQuyenGhi: true);
            if (redirect != null) return redirect;

            return View(new TaoHoSoDauThauDTO
            {
                NgayMoThau = DateOnly.FromDateTime(DateTime.Today),
                NgayNopHoSo = DateOnly.FromDateTime(DateTime.Today.AddDays(10)),
                NgayKhoiCongDuKien = DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
                NgayHoanThanhDuKien = DateOnly.FromDateTime(DateTime.Today.AddMonths(7)),
                ThoiGianThucHien = "6 tháng",
                TrangThai = "Đang chuẩn bị"
            });
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_DAUTHAU", "NV_DAUTHAU")]
        public async Task<IActionResult> Create(TaoHoSoDauThauDTO dto)
        {
            var (_, redirect) = await KiemTraTruyCapAsync(yeuCauQuyenGhi: true);
            if (redirect != null) return redirect;

            var res = await _api.PostAsync("api/DauThau", dto);
            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                return View(dto);
            }

            TempData["Success"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_DAUTHAU", "NV_DAUTHAU")]
        public async Task<IActionResult> Edit(string id)
        {
            var (_, redirect) = await KiemTraTruyCapAsync(yeuCauQuyenGhi: true);
            if (redirect != null) return redirect;

            var res = await _api.GetAsync<HoSoDauThauDTO>($"api/DauThau/{Uri.EscapeDataString(id)}");
            if (!res.ThanhCong || res.DuLieu == null)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            return View(res.DuLieu);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_DAUTHAU", "NV_DAUTHAU")]
        public async Task<IActionResult> Edit(string id, CapNhatHoSoDauThauDTO dto)
        {
            var (_, redirect) = await KiemTraTruyCapAsync(yeuCauQuyenGhi: true);
            if (redirect != null) return redirect;

            var res = await _api.PutAsync($"api/DauThau/{Uri.EscapeDataString(id)}", dto);
            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(Edit), new { id });
            }

            TempData["Success"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_DAUTHAU")]
        public async Task<IActionResult> DongGoi(string id, DongGoiDauThauDTO dto)
        {
            var (_, redirect) = await KiemTraTruyCapAsync(yeuCauQuyenGhi: true);
            if (redirect != null) return redirect;

            var res = await _api.PostAsync($"api/DauThau/{Uri.EscapeDataString(id)}/dong-goi", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }
    }
}
