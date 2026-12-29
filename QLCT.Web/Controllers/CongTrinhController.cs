using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    [BlockSystemAdmin]
    [RequireRoleKeys("GIAM_DOC", "TP_THICONG", "NV_THICONG", "TP_KETOAN", "NV_KETOAN", "TP_DAUTHAU")]
    public class CongTrinhController : Controller
    {
        private readonly ApiService _api;

        public CongTrinhController(ApiService api)
        {
            _api = api;
        }

        private NguoiDungResponseDTO? LayUserHienTai()
        {
            return SessionHelper.GetUser(HttpContext.Session);
        }

        private static bool CoQuyenQuanLyCongTrinh(NguoiDungResponseDTO? user)
        {
            return user != null && (SessionHelper.IsAdminOrManager(user) || SessionHelper.IsPhongThiCong(user));
        }

        private async Task LoadDanhSachManagerAsync()
        {
            var res = await _api.GetAsync<List<NguoiDungResponseDTO>>("api/NguoiDung");
            var dsManager = (res.DuLieu ?? new List<NguoiDungResponseDTO>())
                .Where(u => u.TrangThai == "Hoạt động" && SessionHelper.IsManager(u))
                .ToList();
            ViewBag.DanhSachManager = dsManager;
        }

        // 1. Danh sách & tìm kiếm công trình
        [HttpGet]
        public async Task<IActionResult> Index(string? tuKhoa = null)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");

            List<CongTrinhDTO> dsCongTrinh;
            bool laPhongDoiSoat = SessionHelper.IsDepartment(user, "PKT") || SessionHelper.IsDepartment(user, "PNS") || SessionHelper.IsDepartment(user, "PDT");
            if (SessionHelper.IsUser(user))
            {
                // Phần 3: Nếu hồ sơ chưa đạt 'Chính thức' -> chuyển về Màn hình trống sạch sẽ (không lộ dữ liệu công ty)
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return RedirectToAction("Index", "DuAnCuaToi");
            }

            if (SessionHelper.IsUser(user) && !laPhongDoiSoat)
            {
                // Nhân sự thường (không thuộc PKT/PNS/PDT đối soát) chỉ xem các công trình đang được phân công ('Đang tham gia')
                var cuaToiRes = await _api.GetAsync<List<DuAnCuaToiDTO>>($"api/CongTrinh/cua-toi/{user.MaNd}");
                if (!cuaToiRes.ThanhCong)
                    TempData["Error"] = cuaToiRes.ThongBao;

                var list = (cuaToiRes.DuLieu ?? new List<DuAnCuaToiDTO>())
                    .Select(d => new CongTrinhDTO
                    {
                        MaCt = d.MaCt,
                        TenCongTrinh = d.TenCongTrinh,
                        ChuDauTu = d.ChuDauTu,
                        DiaDiem = d.DiaDiem,
                        GiaTriHopDong = d.GiaTriHopDong,
                        NgayKhoiTao = d.NgayKhoiTao,
                        NgayKhoiCong = d.NgayKhoiCong,
                        NgayHoanThanhDuKien = d.NgayHoanThanhDuKien,
                        ThoiGianThucHien = d.ThoiGianThucHien,
                        MucTieu = d.MucTieu,
                        TomLuoc = d.TomLuoc,
                        TrangThai = d.TrangThai
                    });

                if (!string.IsNullOrWhiteSpace(tuKhoa))
                {
                    string kw = tuKhoa.Trim();
                    list = list.Where(ct =>
                        ct.MaCt.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        ct.TenCongTrinh.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        ct.ChuDauTu.Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                dsCongTrinh = list.ToList();
            }
            else
            {
                string endpoint = string.IsNullOrWhiteSpace(tuKhoa)
                    ? "api/CongTrinh"
                    : $"api/CongTrinh?tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}";

                var result = await _api.GetAsync<List<CongTrinhDTO>>(endpoint);
                if (!result.ThanhCong)
                    TempData["Error"] = result.ThongBao;

                dsCongTrinh = result.DuLieu ?? new List<CongTrinhDTO>();
            }

            ViewBag.TuKhoa = tuKhoa;
            return View(dsCongTrinh);
        }

        // 2. Chi tiết công trình + Thống kê (Function SQL) + Ban chỉ huy
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");

            bool laPhongDoiSoat = SessionHelper.IsDepartment(user, "PKT") || SessionHelper.IsDepartment(user, "PNS") || SessionHelper.IsDepartment(user, "PDT");
            if (SessionHelper.IsUser(user) && !laPhongDoiSoat)
            {
                var cuaToiRes = await _api.GetAsync<List<DuAnCuaToiDTO>>($"api/CongTrinh/cua-toi/{user.MaNd}");
                bool duocPhanCong = cuaToiRes.DuLieu?.Any(x =>
                    string.Equals(x.MaCt, id?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? false;

                if (!duocPhanCong)
                {
                    TempData["Error"] = $"Bạn không có quyền xem chi tiết công trình '{id}' vì chưa được phân công hoặc đã bị thu hồi quyền.";
                    return RedirectToAction("Index", "DuAnCuaToi");
                }
            }

            var ctRes = await _api.GetAsync<CongTrinhDTO>($"api/CongTrinh/{Uri.EscapeDataString(id)}");
            if (!ctRes.ThanhCong || ctRes.DuLieu == null)
            {
                TempData["Error"] = ctRes.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            var thongKeTask = _api.GetAsync<ThongKeCongTrinhDTO>($"api/CongTrinh/{Uri.EscapeDataString(id)}/thong-ke");
            var banChiHuyTask = _api.GetAsync<List<PhanCongDTO>>($"api/CongTrinh/{Uri.EscapeDataString(id)}/phan-cong");
            var nhanSuTask = _api.GetAsync<List<NguoiDungResponseDTO>>("api/NguoiDung");

            await Task.WhenAll(thongKeTask, banChiHuyTask, nhanSuTask);

            var vm = new CongTrinhDetailsViewModel
            {
                CongTrinh = ctRes.DuLieu,
                ThongKe = thongKeTask.Result.DuLieu,
                BanChiHuy = banChiHuyTask.Result.DuLieu ?? new List<PhanCongDTO>(),
                DanhSachNhanSu = (nhanSuTask.Result.DuLieu ?? new List<NguoiDungResponseDTO>())
                    .Where(u => u.TrangThai == "Hoạt động" && !SessionHelper.IsAdminOrManager(u))
                    .ToList()
            };

            return View(vm);
        }

        // 2b. Chỉ Giám đốc khởi tạo dự án mới (POST /api/CongTrinh/khoi-tao) và chọn Manager phụ trách phạm vi
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> KhoiTao()
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có quyền khởi tạo dự án mới.";
                return RedirectToAction(nameof(Index));
            }

            await LoadDanhSachManagerAsync();

            return View(new KhoiTaoDuAnDTO
            {
                NgayKhoiTao = DateOnly.FromDateTime(DateTime.Today),
                NgayKhoiCong = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
                NgayHoanThanhDuKien = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                ThoiGianThucHien = "6 tháng",
                TrangThai = "Đang triển khai"
            });
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> KhoiTao(KhoiTaoDuAnDTO dto)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có quyền khởi tạo dự án mới.";
                return RedirectToAction(nameof(Index));
            }

            dto.NguoiTaoId = user.MaNd;
            var res = await _api.PostDataAsync<CongTrinhDTO>("api/CongTrinh/khoi-tao", dto);
            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                await LoadDanhSachManagerAsync();
                return View(dto);
            }

            TempData["Success"] = $"{res.ThongBao} Bạn có thể phân công nhân sự ngay cho dự án {dto.MaCt.ToUpper()}.";
            return RedirectToAction("Index", "PhanCong", new { maCt = dto.MaCt.Trim().ToUpper() });
        }

        // 3. Thêm mới công trình (FR-04: Chỉ Admin)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public IActionResult Create()
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới được khởi tạo hồ sơ công trình mới.";
                return RedirectToAction(nameof(Index));
            }

            var model = new CongTrinhDTO
            {
                NgayKhoiTao = DateOnly.FromDateTime(DateTime.Today),
                NgayKhoiCong = DateOnly.FromDateTime(DateTime.Today),
                NgayHoanThanhDuKien = DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
                TrangThai = "Đang triển khai"
            };
            return View(model);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> Create(CongTrinhDTO dto)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có quyền thêm công trình.";
                return RedirectToAction(nameof(Index));
            }

            dto.NguoiTaoId = user.MaNd;
            var result = await _api.PostAsync("api/CongTrinh", dto);
            if (!result.ThanhCong)
            {
                ViewBag.Error = result.ThongBao;
                return View(dto);
            }

            TempData["Success"] = result.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 4. Cập nhật công trình (Admin toàn hệ thống hoặc Manager phụ trách đúng dự án đó)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> Edit(string id)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsAdminOrManager(user))
            {
                TempData["Error"] = "Chỉ Admin hoặc Manager phụ trách mới được cập nhật thông tin dự án.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _api.GetAsync<CongTrinhDTO>($"api/CongTrinh/{Uri.EscapeDataString(id)}");
            if (!result.ThanhCong || result.DuLieu == null)
            {
                TempData["Error"] = result.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            if (!SessionHelper.IsGiamDoc(user) && result.DuLieu.NguoiQuanLyId != user.MaNd)
            {
                TempData["Error"] = $"Dự án '{id}' nằm ngoài phạm vi quản lý được giao cho bạn (AC-05).";
                return RedirectToAction(nameof(Index));
            }

            if (SessionHelper.IsGiamDoc(user))
                await LoadDanhSachManagerAsync();

            return View(result.DuLieu);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> Edit(string id, CongTrinhDTO dto)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsAdminOrManager(user))
            {
                TempData["Error"] = "Bạn không có quyền cập nhật công trình.";
                return RedirectToAction(nameof(Index));
            }

            if (!SessionHelper.IsGiamDoc(user))
            {
                var hienTaiRes = await _api.GetAsync<CongTrinhDTO>($"api/CongTrinh/{Uri.EscapeDataString(id)}");
                if (!hienTaiRes.ThanhCong || hienTaiRes.DuLieu == null || hienTaiRes.DuLieu.NguoiQuanLyId != user.MaNd)
                {
                    TempData["Error"] = $"Dự án '{id}' nằm ngoài phạm vi quản lý được giao cho bạn (AC-05).";
                    return RedirectToAction(nameof(Index));
                }
                // Manager không được tự đổi người phụ trách dự án
                dto.NguoiQuanLyId = hienTaiRes.DuLieu.NguoiQuanLyId;
            }

            dto.MaCt = id;
            var result = await _api.PutAsync($"api/CongTrinh/{Uri.EscapeDataString(id)}", dto);
            if (!result.ThanhCong)
            {
                ViewBag.Error = result.ThongBao;
                if (SessionHelper.IsGiamDoc(user))
                    await LoadDanhSachManagerAsync();
                return View(dto);
            }

            TempData["Success"] = result.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 5. Xóa công trình (chỉ Admin)
        [HttpPost]
        [RequireRoleKeys("GIAM_DOC")]
        public async Task<IActionResult> Delete(string id)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có quyền xóa hồ sơ công trình.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _api.DeleteAsync($"api/CongTrinh/{Uri.EscapeDataString(id)}");
            TempData[result.ThanhCong ? "Success" : "Error"] = result.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 6. Phân công nhân sự vào Ban chỉ huy (chuyển qua api/PhanCong để áp đúng phạm vi Manager & Admin > Manager)
        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
        public async Task<IActionResult> ThemPhanCong(PhanCongDTO dto)
        {
            var user = LayUserHienTai();
            if (user == null) return RedirectToAction("Login", "Account");
            if (!SessionHelper.IsAdminOrManager(user))
            {
                TempData["Error"] = "Chỉ Admin hoặc Manager phụ trách mới có quyền phân công nhân sự.";
                return RedirectToAction(nameof(Details), new { id = dto.MaCt });
            }

            var pcDto = new PhanCongDuAnDTO
            {
                MaCt = dto.MaCt,
                MaNd = dto.MaNd,
                VaiTroTrongCt = dto.VaiTroTrongCt,
                NgayThamGia = dto.NgayThamGia,
                NguoiPhanCongId = user.MaNd,
                GhiChu = dto.GhiChu,
                GuiEmailThongBao = false
            };

            var result = await _api.PostAsync("api/PhanCong", pcDto);
            TempData[result.ThanhCong ? "Success" : "Error"] = result.ThongBao;
            return RedirectToAction(nameof(Details), new { id = dto.MaCt });
        }
    }
}
