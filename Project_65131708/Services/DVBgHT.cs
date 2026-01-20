using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Project_65131708.Models;

namespace Project_65131708.Services
{
    public class DVBgHT
    {
        private readonly QLKDNLTPDD_65131708Entities db;

        public DVBgHT(QLKDNLTPDD_65131708Entities context)
        {
            db = context;
        }

        public BgHTData TrichXuatBgHT(string tinNhan)
        {
            if (string.IsNullOrWhiteSpace(tinNhan)) return new BgHTData();

            // Chuyển về chữ thường để dễ so sánh
            var lower = tinNhan.ToLowerInvariant();
            var context = new BgHTData();

            // 1. TRÍCH XUẤT SỐ NGƯỜI
            // Bắt thêm các trường hợp: "4 ng", "4 pax", "4 thành viên"
            var soNguoiMatch = Regex.Match(lower, @"(\d+)\s*(người|ng|ngươi|pax|tv|thành viên)");
            if (soNguoiMatch.Success)
            {
                context.SoNguoi = int.Parse(soNguoiMatch.Groups[1].Value);
            }

            // 2. TRÍCH XUẤT TRẺ EM
            // Thêm từ khóa: "nhóc", "con nít"
            string[] treEmKeywords = { "trẻ em", "trẻ nhỏ", "bé", "con nhỏ", "lười ăn", "biếng ăn", "kén ăn", "nhóc", "con nít" };
            context.CoTreEm = treEmKeywords.Any(k => lower.Contains(k));

            // 3. TRÍCH XUẤT TÌNH TRẠNG SỨC KHỎE (Mở rộng)
            var healthConditions = new HashSet<string>(); // Dùng HashSet để tránh trùng lặp

            // Tiểu đường
            if (CheckKey(lower, "tiểu đường", "tieu duong", "đái tháo đường"))
                healthConditions.Add("tieu_duong");

            // Dị ứng (Tách riêng dị ứng chung và hải sản)
            if (CheckKey(lower, "hải sản", "hai san", "tôm cua"))
                healthConditions.Add("di_ung_hai_san");
            else if (CheckKey(lower, "dị ứng", "di ung", "mẫn cảm"))
                healthConditions.Add("di_ung");

            // Cân nặng
            if (CheckKey(lower, "béo phì", "beo phi", "giảm cân", "giam can", "thừa cân"))
                healthConditions.Add("beo_phi");
            if (CheckKey(lower, "tăng cân", "tang can", "gầy", "còi xương"))
                healthConditions.Add("gay_yeu");

            // Mới: Gout & Bà bầu
            if (CheckKey(lower, "gout", "gút", "axit uric"))
                healthConditions.Add("benh_gout");
            if (CheckKey(lower, "bầu", "thai", "mang thai", "nghén"))
                healthConditions.Add("ba_bau");

            if (lower.Contains("lười ăn") || lower.Contains("biếng ăn") || lower.Contains("kén ăn"))
                healthConditions.Add("be_kho_tinh");

            if (healthConditions.Count > 0)
                context.TinhTrangSK = healthConditions.ToArray();

            // 4. TRÍCH XUẤT CHẾ ĐỘ ĂN (Logic Ưu tiên)
            // Logic cũ dùng if/else sẽ bị lỗi nếu khách nói nhiều chế độ. 
            // Ở đây ta ưu tiên chế độ KHẮT KHE NHẤT để gán vào.

            if (CheckKey(lower, "chay", "vegan"))
                context.CheDo = "an_chay"; // Ưu tiên 1: Ăn chay là quan trọng nhất
            else if (CheckKey(lower, "keto"))
                context.CheDo = "keto";    // Ưu tiên 2: Keto
            else if (CheckKey(lower, "low carb", "das", "ít tinh bột"))
                context.CheDo = "low_carb"; // Ưu tiên 3: Low carb
            else if (CheckKey(lower, "healthy", "eat clean", "lành mạnh", "sạch"))
                context.CheDo = "healthy"; 

            // 5. TRÍCH XUẤT GIÁ (Nâng cấp)
            // Bắt được: "50k", "50 nghìn", "50000"
            var giaMatch = Regex.Match(lower, @"(\d+)(\s*k|\s*nghìn|\s*ngàn|\s*vnd|\s*đ)");
            if (giaMatch.Success)
            {
                decimal value = decimal.Parse(giaMatch.Groups[1].Value);
                // Nếu khách gõ "50k" -> nhân 1000. Nếu gõ "50000" -> giữ nguyên
                if (value < 1000) value = value * 1000;
                context.KhoangGia = value;
            }

            // 6. TÂM TRẠNG / THỜI GIAN
            if (CheckKey(lower, "bận", "nhanh", "gấp", "tốc hành", "lẹ"))
                context.TamTrang = "ban";
            else if (CheckKey(lower, "rảnh", "cuối tuần", "bày vẽ", "cầu kỳ", "chiêu đãi"))
                context.TamTrang = "ranh";

            return context;
        }

        // Hàm phụ trợ để check nhiều từ khóa gọn hơn
        private bool CheckKey(string input, params string[] keys)
        {
            return keys.Any(k => input.Contains(k));
        }

        public void LuuBgHT(long conversationId, BgHTData contextData)
        {
            try
            {
                var json = JsonConvert.SerializeObject(contextData);
                var bgHT = new BgHT
                {
                    ConversationID = conversationId,
                    DuLieuBgHT = json,
                    NgayTao = DateTime.Now
                };

                db.BgHTs.Add(bgHT);
                db.SaveChanges();
            }
            catch
            {
                // Bỏ qua lỗi lưu log để không ảnh hưởng luồng chính
            }
        }

        public BgHTData LayBgHTGanNhat(long conversationId)
        {
            var latest = db.BgHTs
                .Where(b => b.ConversationID == conversationId)
                .OrderByDescending(b => b.NgayTao)
                .FirstOrDefault();

            if (latest == null || string.IsNullOrEmpty(latest.DuLieuBgHT))
                return null;

            try
            {
                return JsonConvert.DeserializeObject<BgHTData>(latest.DuLieuBgHT);
            }
            catch
            {
                return null;
            }
        }
    }
}
