using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    [BlockSystemAdmin]
    [RequireRoleKeys("GIAM_DOC", "TP_THICONG")]
    public class PhanCongController : Controller
    {
        private readonly ApiService _api;

        public PhanCongController(ApiService api)
        {
            _api = api;
        }

        private (NguoiDungResponseDTO? User, IActionResult? Redirect) KiemTraQuyenManager()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return (null, RedirectToAction("Login", "Account"));

            if (!SessionHelper.IsAdminOrManager(user))
            {
                TempData["Error"] = "Chỉ Manager hoặc Admin mới có quyền phân công nhân sự vào dự án.";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? maCt = null)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var ctTask = _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
            var emailTask = _api.GetAsync<List<LichSuEmailDTO>>("api/NguoiDung/admin/lich-su-email?loaiEmail=PHAN_CONG_DU_AN&soLuong=30");

            await Task.WhenAll(ctTask, nsTask, emailTask);

            var dsCt = ctTask.Result.DuLieu ?? new List<CongTrinhDTO>();

            // Giám đốc toàn quyền mọi dự án; Manager chỉ thấy và thao tác phân công trên các dự án được giao phụ trách (AC-05)
            if (!SessionHelper.IsGiamDoc(user))
            {
                bool yeuCauNgoaiPhamVi = !string.IsNullOrWhiteSpace(maCt)
                    && !dsCt.Any(x => string.Equals(x.MaCt, maCt.Trim(), StringComparison.OrdinalIgnoreCase) && x.NguoiQuanLyId == user.MaNd);

                dsCt = dsCt.Where(ct => ct.NguoiQuanLyId == user.MaNd).ToList();

                if (yeuCauNgoaiPhamVi)
                {
                    TempData["Error"] = $"Dự án '{maCt!.Trim()}' nằm ngoài phạm vi quản lý được giao cho bạn (AC-05).";
                    maCt = dsCt.Count > 0 ? dsCt[0].MaCt : null;
                }
            }

            if (string.IsNullOrWhiteSpace(maCt) && dsCt.Count > 0)
                maCt = dsCt[0].MaCt;

            var ctDangChon = dsCt.FirstOrDefault(x => string.Equals(x.MaCt, maCt, StringComparison.OrdinalIgnoreCase));
            var dsPhanCong = new List<PhanCongDuAnDTO>();

            if (ctDangChon != null)
            {
                var pcRes = await _api.GetAsync<List<PhanCongDuAnDTO>>(
                    $"api/PhanCong/cong-trinh/{Uri.EscapeDataString(ctDangChon.MaCt)}?chiDangThamGia=false");
                if (pcRes.ThanhCong && pcRes.DuLieu != null)
                    dsPhanCong = pcRes.DuLieu;
            }

            var allEmails = emailTask.Result.DuLieu ?? new List<LichSuEmailDTO>();
            var filteredEmails = ctDangChon != null
                ? allEmails.Where(e =>
                    (e.TieuDe?.Contains(ctDangChon.MaCt, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (e.NoiDungTomTat?.Contains(ctDangChon.MaCt, StringComparison.OrdinalIgnoreCase) ?? false))
                    .Take(10).ToList()
                : allEmails.Take(10).ToList();

            var vm = new PhanCongIndexViewModel
            {
                MaCtDangChon = ctDangChon?.MaCt,
                CongTrinhDangChon = ctDangChon,
                DanhSachCongTrinh = dsCt,
                DanhSachNhanSuHoatDong = (nsTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>())
                    .Where(ns => ns.DaCoTaiKhoan
                        && ns.TrangThaiTaiKhoan == "Hoạt động"
                        && ns.MaVaiTro != 1
                        && ns.MaVaiTro != 4
                        && ns.MaVaiTro != 6
                        && !string.Equals(ns.TenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(ns.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(ns.TenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(ns.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase))
                    .ToList(),
                DangThamGia = dsPhanCong.Where(x => x.TrangThai == "Đang tham gia").ToList(),
                LichSuThuHoi = dsPhanCong.Where(x => x.TrangThai == "Đã thu hồi").ToList(),
                EmailPhanCongGanDay = filteredEmails
            };

            return View(vm);
        }

        // Gán 1 hoặc nhiều nhân sự vào dự án (tự gửi email độc lập cho từng người)
        [HttpPost]
        public async Task<IActionResult> GanNhanSu(
            string maCt,
            List<int> danhSachMaNd,
            string vaiTroTrongCt,
            string? ghiChu,
            bool guiEmailThongBao = false)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            if (string.IsNullOrWhiteSpace(maCt) || danhSachMaNd == null || danhSachMaNd.Count == 0)
            {
                TempData["Error"] = "Vui lòng chọn dự án và ít nhất 1 nhân sự để phân công.";
                return RedirectToAction(nameof(Index), new { maCt });
            }

            if (danhSachMaNd.Count == 1)
            {
                var dto = new PhanCongDuAnDTO
                {
                    MaCt = maCt.Trim(),
                    MaNd = danhSachMaNd[0],
                    VaiTroTrongCt = vaiTroTrongCt,
                    NguoiPhanCongId = user.MaNd,
                    GhiChu = ghiChu,
                    GuiEmailThongBao = guiEmailThongBao
                };

                var res = await _api.PostWithEmailStatusAsync("api/PhanCong", dto);
                if (!res.ThanhCong)
                    TempData["Error"] = res.ThongBao;
                else
                {
                    TempData["Success"] = res.ThongBao;
                    if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                        TempData["Info"] = $"Trạng thái gửi Email: {res.ThongBaoEmail}";
                }
            }
            else
            {
                var batch = danhSachMaNd.Distinct().Select(maNd => new PhanCongDuAnDTO
                {
                    MaCt = maCt.Trim(),
                    MaNd = maNd,
                    VaiTroTrongCt = vaiTroTrongCt,
                    NguoiPhanCongId = user.MaNd,
                    GhiChu = ghiChu,
                    GuiEmailThongBao = guiEmailThongBao
                }).ToList();

                var res = await _api.PostAsync("api/PhanCong/nhieu-nhan-su", batch);
                TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
                if (res.ThanhCong && guiEmailThongBao)
                    TempData["Info"] = "Hệ thống đã gửi email thông báo độc lập tới từng nhân sự — xem chi tiết ở bảng trạng thái Email bên dưới.";
            }

            return RedirectToAction(nameof(Index), new { maCt });
        }

        // Thu hồi quyền của nhân sự trên dự án
        [HttpPost]
        public async Task<IActionResult> ThuHoiQuyen(string maCt, int maNd, string? lyDo)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var dto = new ThuHoiQuyenDTO
            {
                MaCt = maCt,
                MaNd = maNd,
                NguoiThucHienId = user.MaNd,
                LyDo = lyDo
            };

            var res = await _api.PutAsync("api/PhanCong/thu-hoi", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index), new { maCt });
        }

        // B2 (AC-08): Gửi lại email thông báo phân công lỗi trên đúng bản ghi phân công (không tạo phân công trùng)
        [HttpPost]
        public async Task<IActionResult> GuiLaiEmailPhanCong(int maEmail, string? maCt, bool dungHopThuGiaLap = false)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PostDataAsync<LichSuEmailDTO>(
                $"api/NguoiDung/admin/lich-su-email/{maEmail}/gui-lai",
                new GuiLaiEmailRequestDTO
                {
                    NguoiThucHienId = user.MaNd,
                    DungHopThuGiaLap = dungHopThuGiaLap
                });

            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;
            else if (res.DuLieu?.TrangThaiGui == "Thành công")
                TempData["Success"] = res.ThongBao;
            else
                TempData["Info"] = res.ThongBao;

            return RedirectToAction(nameof(Index), new { maCt });
        }
    }
}
