using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    [BlockSystemAdmin]
    [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG", "TP_KETOAN", "NV_KETOAN")]
    public class NhatKyController : Controller
    {
        private readonly ApiService _api;

        public NhatKyController(ApiService api)
        {
            _api = api;
        }

        private (NguoiDungResponseDTO? User, IActionResult? Redirect) KiemTraQuyenThiCong()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return (null, RedirectToAction("Login", "Account"));

            if (SessionHelper.IsPhongVatTu(user))
            {
                TempData["Error"] = "Phòng Vật tư không có quyền truy cập Nhật ký thi công.";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        private async Task<List<CongTrinhDTO>> LayDanhSachCongTrinhTheoQuyenAsync(NguoiDungResponseDTO user)
        {
            if (SessionHelper.IsUser(user))
            {
                var cuaToi = await _api.GetAsync<List<DuAnCuaToiDTO>>($"api/CongTrinh/cua-toi/{user.MaNd}");
                return (cuaToi.DuLieu ?? new List<DuAnCuaToiDTO>())
                    .Select(d => new CongTrinhDTO
                    {
                        MaCt = d.MaCt,
                        TenCongTrinh = d.TenCongTrinh,
                        ChuDauTu = d.ChuDauTu,
                        TrangThai = d.TrangThai
                    }).ToList();
            }

            var ctRes = await _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            return ctRes.DuLieu ?? new List<CongTrinhDTO>();
        }

        // 1. Danh sách nhật ký thi công theo Công trình
        [HttpGet]
        public async Task<IActionResult> Index(string? maCt = null)
        {
            var (user, redirect) = KiemTraQuyenThiCong();
            if (redirect != null || user == null) return redirect!;

            if (SessionHelper.IsUser(user))
            {
                // Phần 3: Chặn rò dữ liệu công ty khi hồ sơ nhân viên chưa đạt 'Chính thức'
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return RedirectToAction("Index", "DuAnCuaToi");
            }

            var dsCongTrinh = await LayDanhSachCongTrinhTheoQuyenAsync(user);

            // Chặn User xem nhật ký của dự án không được phân công
            if (SessionHelper.IsUser(user) && !string.IsNullOrWhiteSpace(maCt) &&
                !dsCongTrinh.Any(ct => string.Equals(ct.MaCt, maCt.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                TempData["Error"] = $"Bạn không có quyền truy cập nhật ký của công trình '{maCt}'.";
                return RedirectToAction("Index", "DuAnCuaToi");
            }

            // API yêu cầu bắt buộc có maCt -> tự chọn công trình đầu tiên nếu chưa lọc
            if (string.IsNullOrWhiteSpace(maCt) && dsCongTrinh.Count > 0)
                maCt = dsCongTrinh[0].MaCt;

            var dsNhatKy = new List<NhatKyThiCongDTO>();
            if (!string.IsNullOrWhiteSpace(maCt))
            {
                var nhatKyRes = await _api.GetAsync<List<NhatKyThiCongDTO>>(
                    $"api/NhatKy/cong-trinh/{Uri.EscapeDataString(maCt.Trim())}");

                if (!nhatKyRes.ThanhCong)
                    TempData["Error"] = nhatKyRes.ThongBao;
                else
                    dsNhatKy = nhatKyRes.DuLieu ?? new List<NhatKyThiCongDTO>();
            }

            ViewBag.DanhSachCongTrinh = dsCongTrinh;
            ViewBag.MaCt = maCt;

            return View(dsNhatKy);
        }

        // 2. Ghi nhật ký thi công mới
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Create(string? maCt = null)
        {
            var (user, redirect) = KiemTraQuyenThiCong();
            if (redirect != null || user == null) return redirect!;

            var dsCongTrinh = await LayDanhSachCongTrinhTheoQuyenAsync(user);
            if (SessionHelper.IsUser(user) && !string.IsNullOrWhiteSpace(maCt) &&
                !dsCongTrinh.Any(ct => string.Equals(ct.MaCt, maCt.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                TempData["Error"] = $"Bạn không có quyền ghi nhật ký cho công trình '{maCt}'.";
                return RedirectToAction("Index", "DuAnCuaToi");
            }

            ViewBag.DanhSachCongTrinh = dsCongTrinh;

            var model = new TaoNhatKyDTO
            {
                MaCt = maCt ?? string.Empty,
                NgayGhi = DateOnly.FromDateTime(DateTime.Today),
                SoLuongNhanCong = 10,
                TyLeHoanThanh = 0
            };

            return View(model);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Create(TaoNhatKyDTO dto)
        {
            var (user, redirect) = KiemTraQuyenThiCong();
            if (redirect != null || user == null) return redirect!;

            dto.NguoiGhiId = user.MaNd;

            var result = await _api.PostAsync("api/NhatKy", dto);
            if (!result.ThanhCong)
            {
                ViewBag.Error = result.ThongBao;
                ViewBag.DanhSachCongTrinh = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                return View(dto);
            }

            TempData["Success"] = result.ThongBao;
            return RedirectToAction(nameof(Index), new { maCt = dto.MaCt });
        }

        // 3. Cập nhật nhật ký thi công (lấy từ danh sách theo maCt để khớp API)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Edit(int id, string? maCt = null)
        {
            var (user, redirect) = KiemTraQuyenThiCong();
            if (redirect != null || user == null) return redirect!;

            if (string.IsNullOrWhiteSpace(maCt))
            {
                TempData["Error"] = "Thiếu mã công trình để tải nhật ký.";
                return RedirectToAction(nameof(Index));
            }

            if (SessionHelper.IsUser(user))
            {
                var dsCt = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                if (!dsCt.Any(ct => string.Equals(ct.MaCt, maCt.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = $"Bạn không có quyền sửa nhật ký của công trình '{maCt}'.";
                    return RedirectToAction("Index", "DuAnCuaToi");
                }
            }

            var res = await _api.GetAsync<List<NhatKyThiCongDTO>>(
                $"api/NhatKy/cong-trinh/{Uri.EscapeDataString(maCt.Trim())}");

            var nk = res.DuLieu?.FirstOrDefault(x => x.MaNhatKy == id);
            if (!res.ThanhCong || nk == null)
            {
                TempData["Error"] = res.ThanhCong ? "Không tìm thấy bản ghi nhật ký." : res.ThongBao;
                return RedirectToAction(nameof(Index), new { maCt });
            }

            ViewBag.MaNhatKy = nk.MaNhatKy;

            var model = new TaoNhatKyDTO
            {
                MaCt = nk.MaCt,
                NguoiGhiId = nk.NguoiGhiId,
                NgayGhi = nk.NgayGhi,
                ThoiTiet = nk.ThoiTiet,
                SoLuongNhanCong = nk.SoLuongNhanCong,
                NoiDungCongViec = nk.NoiDungCongViec,
                SuCo = nk.SuCo,
                TyLeHoanThanh = nk.TyLeHoanThanh
            };

            return View(model);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Edit(int id, TaoNhatKyDTO dto)
        {
            var (user, redirect) = KiemTraQuyenThiCong();
            if (redirect != null || user == null) return redirect!;

            if (SessionHelper.IsUser(user))
            {
                var dsCt = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                if (!dsCt.Any(ct => string.Equals(ct.MaCt, dto.MaCt?.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = $"Bạn không có quyền sửa nhật ký của công trình '{dto.MaCt}'.";
                    return RedirectToAction("Index", "DuAnCuaToi");
                }
            }

            if (dto.NguoiGhiId <= 0)
                dto.NguoiGhiId = user.MaNd;

            var result = await _api.PutAsync($"api/NhatKy/{id}", dto);
            if (!result.ThanhCong)
            {
                ViewBag.Error = result.ThongBao;
                ViewBag.MaNhatKy = id;
                return View(dto);
            }

            TempData["Success"] = result.ThongBao;
            return RedirectToAction(nameof(Index), new { maCt = dto.MaCt });
        }

        // 4. Xóa nhật ký thi công
        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> Delete(int id, string? maCt = null)
        {
            var (user, redirect) = KiemTraQuyenThiCong();
            if (redirect != null || user == null) return redirect!;

            if (SessionHelper.IsUser(user))
            {
                var dsCt = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                if (string.IsNullOrWhiteSpace(maCt) ||
                    !dsCt.Any(ct => string.Equals(ct.MaCt, maCt.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = "Bạn không có quyền xóa nhật ký của công trình không được phân công.";
                    return RedirectToAction("Index", "DuAnCuaToi");
                }
            }

            var result = await _api.DeleteAsync($"api/NhatKy/{id}");
            TempData[result.ThanhCong ? "Success" : "Error"] = result.ThongBao;
            return RedirectToAction(nameof(Index), new { maCt });
        }
    }
}