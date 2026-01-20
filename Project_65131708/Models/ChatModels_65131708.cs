using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Project_65131708.Models
{
    // ========================================
    // CHAT MODELS - For Chatbot UI/UX
    // ========================================

    public class ChatPayload_65131708
    {
        public string Text { get; set; }
        public string ImageUrl { get; set; }
        public List<ChatProductCard_65131708> Products { get; set; }
        public List<ChatRecipeCard_65131708> Recipes { get; set; }
    }

    public class ChatProductCard_65131708
    {
        public long NguyenLieuID { get; set; }
        public string TenNguyenLieu { get; set; }
        public decimal? Gia { get; set; }
        public string DonVi { get; set; }
        public string ImageUrl { get; set; }
        public string LinkUrl { get; set; }
    }

    public class ChatRecipeCard_65131708
    {
        public long MonAnID { get; set; }
        public string TenMon { get; set; }
        public string ImageUrl { get; set; }
        public string LinkUrl { get; set; }
    }

    public class ChatMessageDto_65131708
    {
        public long Id { get; set; }
        public long UserId { get; set; }
        public string SenderRole { get; set; }
        public DateTime CreatedAt { get; set; }
        public ChatPayload_65131708 Payload { get; set; }
    }

    // ========================================
    // GEMINI API MODELS - For AI Integration
    // ========================================

    // Request gửi đi
    public class GeminiRequest
    {
        public List<GeminiContent> contents { get; set; }
    }

    public class GeminiContent
    {
        public List<GeminiPart> parts { get; set; }
        public string role { get; set; }
    }

    public class GeminiPart
    {
        public string text { get; set; }
    }

    // Response nhận về từ Google (Raw)
    public class GeminiResponse
    {
        public List<Candidate> candidates { get; set; }
    }

    public class Candidate
    {
        public Content content { get; set; }
    }

    public class Content
    {
        public List<Part> parts { get; set; }
    }

    public class Part
    {
        public string text { get; set; }
    }

    // QUAN TRỌNG: Class này dùng để hứng kết quả xử lý cuối cùng
    public class GeminiResult
    {
        public string Message { get; set; } // Lời tư vấn của Bot
        public List<long> SuggestedDishIds { get; set; } = new List<long>(); // Danh sách ID món ăn Bot chọn
        public List<long> SuggestedIngredientIds { get; set; } = new List<long>(); // Danh sách ID nguyên liệu gợi ý (cross-sell)
    }

    // ========================================
    // CONTEXT MODELS - For Personalized Suggestions
    // ========================================

    /// <summary>
    /// Dữ liệu bối cảnh - Context Data
    /// Cấu trúc dữ liệu được lưu trong DuLieuBgHT
    /// </summary>
    public class BgHTData
    {
        /// <summary>Số người ăn</summary>
        [JsonProperty("so_nguoi")]
        public int? SoNguoi { get; set; }

        /// <summary>Có trẻ em không</summary>
        [JsonProperty("co_tre_em")]
        public bool CoTreEm { get; set; }

        /// <summary>Tình trạng sức khỏe (mảng string)</summary>
        [JsonProperty("tinh_trang_sk")]
        public string[] TinhTrangSK { get; set; }

        /// <summary>Chế độ ăn (vegetarian, low_carb, keto, healthy...)</summary>
        [JsonProperty("che_do")]
        public string CheDo { get; set; }

        /// <summary>Khoảng giá mong muốn</summary>
        [JsonProperty("khoang_gia")]
        public decimal? KhoangGia { get; set; }

        /// <summary>Tâm trạng/thời gian (busy, free...)</summary>
        [JsonProperty("tam_trang")]
        public string TamTrang { get; set; }
    }
}
