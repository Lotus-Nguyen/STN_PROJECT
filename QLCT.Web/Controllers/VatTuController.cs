using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    [BlockSystemAdmin]
    [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG", "TP_VATTU", "NV_VATTU", "TP_KETOAN", "NV_KETOAN")]
    public class VatTuController : Controller
    {
        private readonly ApiService _api;

        public VatTuController(ApiService api)
        {
            _api = api;
        }

        private NguoiDungResponseDTO? LayUserHienTai()
        {
            return SessionHelper.GetUser(HttpContext.Session);
        }

        private static bool LaPhongDoiSoatHoacDuyetVatTu(NguoiDungResponseDTO user)
        {
            return SessionHelper.IsPhongVatTu(user) || SessionHelper.IsDepartment(user, "PKT");
        }

        private async Task<List<CongTrinhDTO>> LayDanhSachCongTrinhTheoQuyenAsync(NguoiDungResponseDTO user)
        {
            if (SessionHelper.IsUser(user) && !LaPhongDoiSoatHoacDuyetVatTu(user))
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

        // 1. Danh sách phiếu yêu cầu vật tư (hỗ trợ lọc theo Công trình & Trạng thái)
        [HttpGet]
        public async Task<IActionResult> Index(string? maCt = null, string? trangThai = null)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");

            if (SessionHelper.IsUser(user))
            {
                // Phần 3: Chặn rò dữ liệu công ty khi hồ sơ nhân viên chưa đạt 'Chính thức'
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return RedirectToAction("Index", "DuAnCuaToi");
            }

            var dsCongTrinh = await LayDanhSachCongTrinhTheoQuyenAsync(user);
            var allowedCodes = dsCongTrinh
                .Select(c => c.MaCt)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // Chặn User (không thuộc PVT/PKT) xem phiếu vật tư của dự án không được phân công
            if (SessionHelper.IsUser(user) && !LaPhongDoiSoatHoacDuyetVatTu(user) && !string.IsNullOrWhiteSpace(maCt) && !allowedCodes.Contains(maCt.Trim()))
            {
                TempData["Error"] = $"Bạn không có quyền xem phiếu vật tư của công trình '{maCt}'.";
                return RedirectToAction("Index", "DuAnCuaToi");
            }

            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(maCt))
                queryParams.Add($"maCt={Uri.EscapeDataString(maCt.Trim())}");
            if (!string.IsNullOrWhiteSpace(trangThai))
                queryParams.Add($"trangThai={Uri.EscapeDataString(trangThai.Trim())}");

            string endpoint = queryParams.Count > 0
                ? $"api/VatTu?{string.Join("&", queryParams)}"
                : "api/VatTu";

            var phieuRes = await _api.GetAsync<List<PhieuVatTuDTO>>(endpoint);
            if (!phieuRes.ThanhCong)
                TempData["Error"] = phieuRes.ThongBao;

            var dsPhieu = phieuRes.DuLieu ?? new List<PhieuVatTuDTO>();
            if (SessionHelper.IsUser(user) && !LaPhongDoiSoatHoacDuyetVatTu(user))
                dsPhieu = dsPhieu.Where(p => allowedCodes.Contains(p.MaCt)).ToList();

            ViewBag.DanhSachCongTrinh = dsCongTrinh;
            ViewBag.MaCt = maCt;
            ViewBag.TrangThai = trangThai;

            return View(dsPhieu);
        }

        // 2. Xem chi tiết 1 phiếu vật tư (kèm khung Duyệt/Từ chối nếu có quyền)
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");

            var result = await _api.GetAsync<PhieuVatTuDTO>($"api/VatTu/{id}");
            if (!result.ThanhCong || result.DuLieu == null)
            {
                TempData["Error"] = result.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            if (SessionHelper.IsUser(user) && !LaPhongDoiSoatHoacDuyetVatTu(user))
            {
                var dsCt = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                if (!dsCt.Any(c => string.Equals(c.MaCt, result.DuLieu.MaCt, StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = $"Bạn không có quyền xem chi tiết phiếu vật tư của công trình '{result.DuLieu.MaCt}'.";
                    return RedirectToAction("Index", "DuAnCuaToi");
                }
            }

            return View(result.DuLieu);
        }

        // 3. Tạo phiếu yêu cầu vật tư mới (Admin, Manager, Phòng Thi công & User đang tham gia dự án)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Create(string? maCt = null)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (SessionHelper.IsPhongVatTu(user))
            {
                TempData["Error"] = "Phòng Vật tư chịu trách nhiệm duyệt phiếu, không tự lập phiếu yêu cầu vật tư.";
                return RedirectToAction(nameof(Index));
            }

            var dsCongTrinh = await LayDanhSachCongTrinhTheoQuyenAsync(user);
            if (SessionHelper.IsUser(user) && !string.IsNullOrWhiteSpace(maCt) &&
                !dsCongTrinh.Any(c => string.Equals(c.MaCt, maCt.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                TempData["Error"] = $"Bạn không có quyền lập phiếu vật tư cho công trình '{maCt}'.";
                return RedirectToAction("Index", "DuAnCuaToi");
            }

            ViewBag.DanhSachCongTrinh = dsCongTrinh;

            var model = new TaoPhieuVatTuDTO
            {
                MaCt = maCt ?? string.Empty,
                ChiTietVatTus = new List<ChiTietVatTuDTO> { new ChiTietVatTuDTO() }
            };

            return View(model);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Create(TaoPhieuVatTuDTO dto)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (SessionHelper.IsPhongVatTu(user))
            {
                TempData["Error"] = "Bạn không có quyền lập phiếu yêu cầu vật tư.";
                return RedirectToAction(nameof(Index));
            }

            // Gán người yêu cầu trực tiếp từ phiên đăng nhập hiện tại
            dto.NguoiYeuCauId = user.MaNd;

            var result = await _api.PostAsync("api/VatTu", dto);
            if (!result.ThanhCong)
            {
                ViewBag.Error = result.ThongBao;
                ViewBag.DanhSachCongTrinh = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                if (dto.ChiTietVatTus == null || dto.ChiTietVatTus.Count == 0)
                    dto.ChiTietVatTus = new List<ChiTietVatTuDTO> { new ChiTietVatTuDTO() };
                return View(dto);
            }

            TempData["Success"] = result.ThongBao;
            return RedirectToAction(nameof(Index), new { maCt = dto.MaCt });
        }

        // 4. Duyệt hoặc Từ chối phiếu (Admin & Phòng Vật tư)
        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_VATTU", "TP_KETOAN")]
        public async Task<IActionResult> Duyet(int id, string trangThaiDuyet, string? ghiChu)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsGiamDoc(user) && !SessionHelper.IsPhongVatTu(user) && !SessionHelper.IsDepartment(user, "PKT"))
            {
                TempData["Error"] = "Chỉ Giám đốc, Phòng Vật tư (PVT) hoặc Phòng Kế toán (PKT) mới có quyền duyệt phiếu.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var dto = new DuyetPhieuVatTuDTO
            {
                TrangThaiDuyet = trangThaiDuyet,
                GhiChu = ghiChu
            };

            var result = await _api.PutAsync($"api/VatTu/{id}/duyet", dto);
            TempData[result.ThanhCong ? "Success" : "Error"] = result.ThongBao;
            return RedirectToAction(nameof(Details), new { id });
        }

        // 5. Xóa phiếu đang Chờ duyệt (Admin, Manager, Phòng Thi công & User - đồng nhất với quyền lập phiếu)
        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG")]
        public async Task<IActionResult> Delete(int id)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (SessionHelper.IsPhongVatTu(user))
            {
                TempData["Error"] = "Phòng Vật tư không có quyền xóa phiếu yêu cầu vật tư.";
                return RedirectToAction(nameof(Index));
            }

            if (SessionHelper.IsUser(user))
            {
                var phieuRes = await _api.GetAsync<PhieuVatTuDTO>($"api/VatTu/{id}");
                var dsCt = await LayDanhSachCongTrinhTheoQuyenAsync(user);
                if (!phieuRes.ThanhCong || phieuRes.DuLieu == null ||
                    !dsCt.Any(c => string.Equals(c.MaCt, phieuRes.DuLieu.MaCt, StringComparison.OrdinalIgnoreCase)))
                {
                    TempData["Error"] = "Bạn không có quyền xóa phiếu vật tư của dự án không được phân công.";
                    return RedirectToAction("Index", "DuAnCuaToi");
                }
            }

            var result = await _api.DeleteAsync($"api/VatTu/{id}");
            TempData[result.ThanhCong ? "Success" : "Error"] = result.ThongBao;
            return RedirectToAction(nameof(Index));
        }
    }
}