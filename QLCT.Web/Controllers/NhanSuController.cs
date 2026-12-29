using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    [BlockSystemAdmin]
    public class NhanSuController : Controller
    {
        private readonly ApiService _api;

        public NhanSuController(ApiService api)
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
                TempData["Error"] = "Chỉ Manager hoặc Admin mới có quyền quản lý Hồ sơ Nhân sự.";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        // 1. Danh sách hồ sơ nhân sự kèm bộ lọc (Chỉ Giám đốc & Trưởng phòng Nhân sự — PNS)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_NHANSU")]
        public async Task<IActionResult> Index(int? maPhongBan = null, string? trangThai = null, string? tuKhoa = null)
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var qs = new List<string>();
            if (maPhongBan.HasValue) qs.Add($"maPhongBan={maPhongBan.Value}");
            if (!string.IsNullOrWhiteSpace(trangThai)) qs.Add($"trangThai={Uri.EscapeDataString(trangThai.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuKhoa)) qs.Add($"tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}");

            string endpoint = qs.Count > 0 ? $"api/NhanSu?{string.Join("&", qs)}" : "api/NhanSu";

            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>(endpoint);
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(nsTask, pbTask);

            if (!nsTask.Result.ThanhCong)
                TempData["Error"] = nsTask.Result.ThongBao;

            ViewBag.DanhSachPhongBan = pbTask.Result.DuLieu ?? new List<PhongBanDTO>();
            ViewBag.MaPhongBan = maPhongBan;
            ViewBag.TrangThai = trangThai;
            ViewBag.TuKhoa = tuKhoa;

            return View(nsTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>());
        }

        // 2. FR-03: Lập hồ sơ lý lịch nhân sự (Chỉ Giám đốc & Trưởng phòng TC–HC)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> Create()
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var pbRes = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            ViewBag.DanhSachPhongBan = pbRes.DuLieu ?? new List<PhongBanDTO>();

            return View(new LapHoSoNhanSuDTO
            {
                CapBac = "Nhân viên",
                ChucDanh = "Kỹ sư hiện trường",
                NgayVaoLam = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> Create(LapHoSoNhanSuDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            dto.NguoiTaoId = user.MaNd;
            var res = await _api.PostDataAsync<HoSoNhanSuDTO>("api/NhanSu/ho-so", dto);

            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                var pbRes = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
                ViewBag.DanhSachPhongBan = pbRes.DuLieu ?? new List<PhongBanDTO>();
                return View(dto);
            }

            TempData["Success"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 2b. Mục 2.2: Giám đốc tạo tài khoản tinh gọn (Manager/NhanVien + Combobox phòng ban)
        //              Manager tạo tài khoản tinh gọn (chỉ NhanVien đúng phòng mình)
        [HttpGet]
        public async Task<IActionResult> TaoTaiKhoanTinhGon()
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var pbRes = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            var dsPb = pbRes.DuLieu ?? new List<PhongBanDTO>();
            bool laGiamDoc = SessionHelper.IsGiamDoc(user);

            ViewBag.LaGiamDoc = laGiamDoc;
            ViewBag.DanhSachPhongBan = laGiamDoc
                ? dsPb
                : dsPb.Where(p => p.MaPhongBan == user.MaPhongBan).ToList();
            ViewBag.TenPhongBanCuaManager = user.TenPhongBan;

            return View(new TaoTaiKhoanTinhGonDTO
            {
                VaiTro = "NhanVien",
                MaPhongBan = laGiamDoc ? null : user.MaPhongBan,
                GuiEmailThongBao = true,
                DungHopThuGiaLap = true
            });
        }

        [HttpPost]
        public async Task<IActionResult> TaoTaiKhoanTinhGon(TaoTaiKhoanTinhGonDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            bool laGiamDoc = SessionHelper.IsGiamDoc(user);
            if (!laGiamDoc)
            {
                dto.VaiTro = "NhanVien";
                dto.MaPhongBan = user.MaPhongBan;
            }

            var res = await _api.PostWithEmailStatusAsync("api/NguoiDung/tao-tai-khoan-tinh-gon", dto);
            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                var pbRes = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
                var dsPb = pbRes.DuLieu ?? new List<PhongBanDTO>();
                ViewBag.LaGiamDoc = laGiamDoc;
                ViewBag.DanhSachPhongBan = laGiamDoc
                    ? dsPb
                    : dsPb.Where(p => p.MaPhongBan == user.MaPhongBan).ToList();
                ViewBag.TenPhongBanCuaManager = user.TenPhongBan;
                return View(dto);
            }

            TempData["Success"] = res.ThongBao;
            if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                TempData["Info"] = $"Trạng thái Email: {res.ThongBaoEmail}";

            return RedirectToAction(nameof(Index));
        }

        // 3. Chi tiết & chỉnh sửa hồ sơ nhân sự (Chỉ Giám đốc & Trưởng phòng TC–HC)
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> Edit(int id)
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var hsTask = _api.GetAsync<HoSoNhanSuDTO>($"api/NhanSu/{id}");
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(hsTask, pbTask);

            if (!hsTask.Result.ThanhCong || hsTask.Result.DuLieu == null)
            {
                TempData["Error"] = hsTask.Result.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            ViewBag.DanhSachPhongBan = pbTask.Result.DuLieu ?? new List<PhongBanDTO>();
            return View(hsTask.Result.DuLieu);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> Edit(int id, CapNhatHoSoNhanSuDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            dto.NguoiThucHienId = user.MaNd;
            var res = await _api.PutAsync($"api/NhanSu/{id}", dto);
            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(Edit), new { id });
            }

            TempData["Success"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 4. Thu hồi tài khoản nhân sự (FR-02: Chỉ Admin có thẩm quyền)
        [HttpPost]
        public async Task<IActionResult> ThuHoiTaiKhoan(int id, string? lyDo)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có thẩm quyền thu hồi tài khoản đăng nhập nghiệp vụ.";
                return RedirectToAction(nameof(Index));
            }

            var res = await _api.PutAsync($"api/NhanSu/{id}/thu-hoi-tai-khoan", new CapNhatTrangThaiTaiKhoanDTO
            {
                NguoiThucHienId = user.MaNd,
                LyDo = lyDo
            });

            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 5. Kích hoạt lại tài khoản nhân sự (FR-02: Chỉ Admin có thẩm quyền)
        [HttpPost]
        public async Task<IActionResult> KichHoatTaiKhoan(int id, string? lyDo)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có thẩm quyền kích hoạt lại tài khoản đăng nhập nghiệp vụ.";
                return RedirectToAction(nameof(Index));
            }

            var res = await _api.PutAsync($"api/NhanSu/{id}/kich-hoat-tai-khoan", new CapNhatTrangThaiTaiKhoanDTO
            {
                NguoiThucHienId = user.MaNd,
                LyDo = lyDo ?? "Kích hoạt lại tài khoản làm việc"
            });

            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // PHẦN 3: GIÁM ĐỐC / MANAGER XEM HỒ SƠ + TẢI CV + PHÊ DUYỆT / TỪ CHỐI
        // ============================================================

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC")]
        public async Task<IActionResult> DuyetHoSo(string? trangThaiDuyet = null)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            if (string.IsNullOrWhiteSpace(trangThaiDuyet))
                trangThaiDuyet = SessionHelper.IsGiamDoc(user) ? "Chờ Giám đốc duyệt" : "Chờ duyệt";

            string endpoint = string.Equals(trangThaiDuyet, "TatCa", StringComparison.OrdinalIgnoreCase)
                ? "api/NhanSu/cho-duyet"
                : $"api/NhanSu/cho-duyet?trangThaiDuyet={Uri.EscapeDataString(trangThaiDuyet)}";

            var res = await _api.GetAsync<List<HoSoNhanSuDTO>>(endpoint);
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            ViewBag.TrangThaiDuyet = trangThaiDuyet;
            ViewBag.CurrentUser = user;
            return View(res.DuLieu ?? new List<HoSoNhanSuDTO>());
        }

        [HttpGet]
        public async Task<IActionResult> TaiCv(int id)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.GetFileAsync($"api/NhanSu/{id}/cv");
            if (!res.ThanhCong || res.Bytes == null)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(DuyetHoSo));
            }

            return File(res.Bytes, res.ContentType, res.FileName);
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC")]
        public async Task<IActionResult> PheDuyet(int id, string? ghiChu, string? trangThaiDuyet = "Chờ duyệt")
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PutAsync($"api/NhanSu/{id}/phe-duyet", new PheDuyetHoSoDTO
            {
                GhiChu = ghiChu,
                GuiEmailThongBao = true,
                DungHopThuGiaLap = true
            });

            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(DuyetHoSo), new { trangThaiDuyet });
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC")]
        public async Task<IActionResult> TuChoi(int id, string lyDoTuChoi, string? trangThaiDuyet = "Chờ duyệt")
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PutAsync($"api/NhanSu/{id}/tu-choi", new TuChoiHoSoDTO
            {
                LyDoTuChoi = lyDoTuChoi,
                GuiEmailThongBao = true,
                DungHopThuGiaLap = true
            });

            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(DuyetHoSo), new { trangThaiDuyet });
        }

        // ============================================================
        // PHẦN 5 (PHÒNG NHÂN SỰ — PNS): THEO DÕI NHÂN SỰ & HOẠT ĐỘNG CÔNG TRÌNH
        // ============================================================

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC", "NV_TCHC", "TP_KETOAN", "NV_KETOAN")]
        public async Task<IActionResult> TheoDoiCongTrinh(string? maCt = null, string? tuKhoa = null, bool chiDangThamGia = false)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");
            if (SessionHelper.IsAdmin(user)) return RedirectToAction("Index", "Admin", new { blocked = "business" });

            if (SessionHelper.IsUser(user))
            {
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return RedirectToAction("Index", "DuAnCuaToi");
            }

            bool coQuyen = SessionHelper.IsGiamDoc(user)
                || SessionHelper.IsManager(user)
                || SessionHelper.IsPhongToChucHanhChinh(user)
                || SessionHelper.IsDepartment(user, "PKT");

            if (!coQuyen)
            {
                TempData["Error"] = "Chỉ Giám đốc, Phòng Nhân sự (PNS), Phòng Kế toán (đối soát) hoặc Manager mới có quyền theo dõi nhân sự công trình.";
                return RedirectToAction("Index", "Home");
            }

            var qs = new List<string>();
            if (!string.IsNullOrWhiteSpace(maCt)) qs.Add($"maCt={Uri.EscapeDataString(maCt.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuKhoa)) qs.Add($"tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}");
            if (chiDangThamGia) qs.Add("chiDangThamGia=true");

            string endpoint = qs.Count > 0
                ? $"api/NhanSu/theo-doi-cong-trinh?{string.Join("&", qs)}"
                : "api/NhanSu/theo-doi-cong-trinh";

            var tdTask = _api.GetAsync<List<NhanSuTheoDoiCongTrinhDTO>>(endpoint);
            var ctTask = _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            await Task.WhenAll(tdTask, ctTask);

            if (!tdTask.Result.ThanhCong)
                TempData["Error"] = tdTask.Result.ThongBao;

            ViewBag.DanhSachCongTrinh = ctTask.Result.DuLieu ?? new List<CongTrinhDTO>();
            ViewBag.MaCt = maCt;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.ChiDangThamGia = chiDangThamGia;
            ViewBag.CurrentUser = user;
            return View(tdTask.Result.DuLieu ?? new List<NhanSuTheoDoiCongTrinhDTO>());
        }

        // ============================================================
        // PHẦN 3 (V3) — BƯỚC 1: GIÁM ĐỐC TẠO TÀI KHOẢN TRƯỞNG PHÒNG TỔ CHỨC – HÀNH CHÍNH
        // ============================================================

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC")]
        public async Task<IActionResult> TaoTruongPhongTchc()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có quyền tạo tài khoản cho Trưởng phòng Tổ chức – Hành chính.";
                return RedirectToAction("Index", "Home");
            }

            var nsRes = await _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
            var dsTpTchc = (nsRes.DuLieu ?? new List<HoSoNhanSuDTO>())
                .Where(x => string.Equals(x.MaCodePhongBan, "PTCHC", StringComparison.OrdinalIgnoreCase) && x.MaVaiTro == 4)
                .ToList();

            ViewBag.DanhSachTruongPhongTchc = dsTpTchc;
            return View(new TaoTruongPhongTchcDTO
            {
                ChucDanh = "Trưởng phòng Tổ chức – Hành chính",
                GuiEmailThongBao = true,
                DungHopThuGiaLap = true
            });
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC")]
        public async Task<IActionResult> TaoTruongPhongTchc(TaoTruongPhongTchcDTO dto)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            if (!SessionHelper.IsGiamDoc(user))
            {
                TempData["Error"] = "Chỉ Giám đốc mới có quyền tạo tài khoản cho Trưởng phòng Tổ chức – Hành chính.";
                return RedirectToAction("Index", "Home");
            }

            var res = await _api.PostWithEmailStatusAsync("api/NguoiDung/giam-doc/tao-truong-phong-tchc", dto);
            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                var nsRes = await _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
                ViewBag.DanhSachTruongPhongTchc = (nsRes.DuLieu ?? new List<HoSoNhanSuDTO>())
                    .Where(x => string.Equals(x.MaCodePhongBan, "PTCHC", StringComparison.OrdinalIgnoreCase) && x.MaVaiTro == 4)
                    .ToList();
                return View(dto);
            }

            TempData["Success"] = res.ThongBao;
            if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                TempData["Info"] = $"Trạng thái Email: {res.ThongBaoEmail}";

            return RedirectToAction(nameof(TaoTruongPhongTchc));
        }

        // ============================================================
        // PHẦN 3 (V3) — BƯỚC 2: TRƯỞNG PHÒNG TỔ CHỨC – HÀNH CHÍNH (PTCHC) LẬP HỒ SƠ TRÌNH GIÁM ĐỐC DUYỆT
        // ============================================================

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> TrinhDuyetHoSo(string? trangThaiDuyet = null)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            string endpoint = string.IsNullOrWhiteSpace(trangThaiDuyet) || trangThaiDuyet == "TatCa"
                ? "api/NhanSu/tchc/ho-so-trinh-duyet"
                : $"api/NhanSu/tchc/ho-so-trinh-duyet?trangThaiDuyet={Uri.EscapeDataString(trangThaiDuyet)}";

            var hsTask = _api.GetAsync<List<HoSoNhanSuDTO>>(endpoint);
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(hsTask, pbTask);

            if (!hsTask.Result.ThanhCong)
                TempData["Error"] = hsTask.Result.ThongBao;

            var dsPbHoatDong = (pbTask.Result.DuLieu ?? new List<PhongBanDTO>())
                .Where(p => p.TrangThai == "Hoạt động" && !string.Equals(p.MaCode, "BGD", StringComparison.OrdinalIgnoreCase))
                .ToList();

            ViewBag.DanhSachPhongBan = dsPbHoatDong;
            ViewBag.TrangThaiDuyet = trangThaiDuyet ?? "TatCa";
            ViewBag.CurrentUser = user;
            ViewBag.CoQuyenLapHoSo = true;
            ViewBag.CoQuyenCapTaiKhoan = SessionHelper.IsGiamDoc(user);
            ViewBag.ActionFilter = nameof(TrinhDuyetHoSo);

            return View(hsTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>());
        }

        // ============================================================
        // PHẦN 3 (V3) — BƯỚC 4 & 5: PHÒNG NHÂN SỰ (PNS) XEM TRẠNG THÁI DUYỆT -> CẤP TK, GÁN VAI TRÒ & GỬI EMAIL
        // ============================================================

        [HttpGet]
        [RequireRoleKeys("GIAM_DOC", "TP_NHANSU", "NV_NHANSU")]
        public async Task<IActionResult> CapTaiKhoanNhanSu(string? trangThaiDuyet = null)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            string endpoint = string.IsNullOrWhiteSpace(trangThaiDuyet) || trangThaiDuyet == "TatCa"
                ? "api/NhanSu/tchc/ho-so-trinh-duyet"
                : $"api/NhanSu/tchc/ho-so-trinh-duyet?trangThaiDuyet={Uri.EscapeDataString(trangThaiDuyet)}";

            var hsTask = _api.GetAsync<List<HoSoNhanSuDTO>>(endpoint);
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(hsTask, pbTask);

            if (!hsTask.Result.ThanhCong)
                TempData["Error"] = hsTask.Result.ThongBao;

            var dsPbHoatDong = (pbTask.Result.DuLieu ?? new List<PhongBanDTO>())
                .Where(p => p.TrangThai == "Hoạt động" && !string.Equals(p.MaCode, "BGD", StringComparison.OrdinalIgnoreCase))
                .ToList();

            ViewBag.DanhSachPhongBan = dsPbHoatDong;
            ViewBag.TrangThaiDuyet = trangThaiDuyet ?? "TatCa";
            ViewBag.CurrentUser = user;
            ViewBag.CoQuyenLapHoSo = false;
            ViewBag.CoQuyenCapTaiKhoan = true;
            ViewBag.ActionFilter = nameof(CapTaiKhoanNhanSu);

            return View("TrinhDuyetHoSo", hsTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>());
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> LapHoSoTrinhDuyet(LapHoSoTrinhDuyetDTO dto)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            var res = await _api.PostDataAsync<HoSoNhanSuDTO>("api/NhanSu/tchc/lap-ho-so", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(TrinhDuyetHoSo));
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_TCHC")]
        public async Task<IActionResult> GuiTrinhGiamDoc(int id)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            var res = await _api.PostAsync($"api/NhanSu/tchc/{id}/gui-giam-doc-duyet", new { });
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(TrinhDuyetHoSo));
        }

        [HttpPost]
        [RequireRoleKeys("GIAM_DOC", "TP_NHANSU", "NV_NHANSU")]
        public async Task<IActionResult> CapTaiKhoanTchc(TchcCapTaiKhoanDTO dto)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            var res = await _api.PostWithEmailStatusAsync("api/NhanSu/tchc/cap-tai-khoan", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            if (res.ThanhCong && !string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                TempData["Info"] = $"Trạng thái Email: {res.ThongBaoEmail}";

            return RedirectToAction(nameof(CapTaiKhoanNhanSu));
        }
    }
}
