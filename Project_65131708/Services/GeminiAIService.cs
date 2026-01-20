using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions; // QUAN TRỌNG
using System.Threading.Tasks;
using System.Configuration;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Project_65131708.Models;

namespace Project_65131708.Services
{
    public class GeminiAIService
    {
        private static readonly HttpClient client = new HttpClient();
        private readonly List<string> apiKeys;
        private readonly bool isEnabled;
        private static int apiKeyIndex = 0;

        // Dùng Gemini 2.5 Flash - đã test OK với API keys
        private const string GEMINI_API_URL = "https://generativelanguage.googleapis.com/v1/models/gemini-2.5-flash:generateContent";

        public GeminiAIService()
        {
            apiKeys = GetApiKeysFromConfig();
            isEnabled = bool.TryParse(ConfigurationManager.AppSettings["EnableGeminiAI"], out bool enabled) && enabled;
        }

        public bool IsEnabled => isEnabled && apiKeys != null && apiKeys.Count > 0;

        public async Task<GeminiResult> GetResponseAsync(string userMessage, string systemContext, string menuJson, string ingredientsJson = null, List<ChatMessageDto_65131708> conversationHistory = null, byte[] imageBytes = null, string imageMimeType = null)
        {
            if (!IsEnabled) return null;

            try
            {
                var normalizedMessage = (userMessage ?? "").Trim();
                if (imageBytes == null && IsGreetingOrSmallTalk(normalizedMessage))
                {
                    return new GeminiResult
                    {
                        Message = "Chào bạn! 👋 Mình là trợ lý ảo của Đông Dương Shop đây.\n\n" +
                                 "🥬 Bên mình chuyên BÁN NGUYÊN LIỆU TƯƠI NGON với đủ loại: Nấm hương, Nấm kim châm, Sườn heo, Thịt bò, Rau củ quả... Hàng MỚI VỀ mỗi ngày, siêu tươi luôn á! 🌟\n\n" +
                                 "Bạn muốn tìm nguyên liệu gì hoặc cần gợi ý công thức nấu ăn không? Mình sẵn sàng tư vấn nha! 😊✨",
                        SuggestedDishIds = new List<long>()
                    };
                }

                bool hasImage = imageBytes != null && imageBytes.Length > 0;
                var effectiveUserMessage = userMessage;
                if (hasImage && string.IsNullOrWhiteSpace(effectiveUserMessage))
                {
                    effectiveUserMessage = "Bạn hãy quan sát ảnh và mô tả nội dung chính, sau đó trả lời phù hợp cho khách.";
                }

                bool includeMenu = ShouldIncludeMenu(normalizedMessage);
                if (!includeMenu) { menuJson = null; ingredientsJson = null; }

                string prompt = BuildPrompt(effectiveUserMessage, systemContext, menuJson, ingredientsJson, includeMenu, hasImage, conversationHistory);

                var parts = new List<object> { new { text = prompt } };
                if (hasImage)
                {
                    var mime = string.IsNullOrWhiteSpace(imageMimeType) ? "image/jpeg" : imageMimeType;
                    parts.Add(new
                    {
                        inlineData = new
                        {
                            mimeType = mime,
                            data = Convert.ToBase64String(imageBytes)
                        }
                    });
                }

                var requestBody = new
                {
                    contents = new[] { new { parts = parts.ToArray() } },


                    generationConfig = new
                    {
                        temperature = 0.8, 
                        maxOutputTokens = 2000 
                        
                    }
                };

                string jsonPayload = JsonConvert.SerializeObject(requestBody);

                for (var attempt = 0; attempt < apiKeys.Count; attempt++)
                {
                    var key = GetNextApiKey();
                    if (string.IsNullOrWhiteSpace(key)) continue;

                    // Ẩn một phần key để bảo mật (chỉ hiển thị 8 ký tự cuối)
                    var keyPreview = key.Length > 8 ? "..." + key.Substring(key.Length - 8) : key;
                    System.Diagnostics.Debug.WriteLine($"🔑 [Attempt {attempt + 1}/{apiKeys.Count}] Đang thử API Key: {keyPreview}");

                    string url = $"{GEMINI_API_URL}?key={key}";
                    using (var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json"))
                    {
                        var response = await client.PostAsync(url, content);
                        string responseBody = await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            // Kiểm tra nếu là lỗi quota
                            bool isQuotaError = responseBody.Contains("RESOURCE_EXHAUSTED") || 
                                               responseBody.Contains("quota") || 
                                               (int)response.StatusCode == 429; 
                            
                            if (isQuotaError)
                            {
                                System.Diagnostics.Debug.WriteLine($"⚠️ API Key {keyPreview} HẾT QUOTA! Đang thử key tiếp theo...");
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"❌ API Key {keyPreview} LỖI: {response.StatusCode} - {responseBody.Substring(0, Math.Min(200, responseBody.Length))}");
                            }
                            continue;
                        }

                        var parsed = ParseGeminiResponse(responseBody);
                        if (parsed == null)
                        {
                            System.Diagnostics.Debug.WriteLine($"⚠️ Không parse được response từ API Key {keyPreview}");
                            continue;
                        }

                        System.Diagnostics.Debug.WriteLine($"✅ THÀNH CÔNG với API Key {keyPreview}!");
                        return parsed;
                    }
                }
                
                // Nếu tất cả keys đều fail
                System.Diagnostics.Debug.WriteLine($"💥 TẤT CẢ {apiKeys.Count} API KEYS ĐỀU THẤT BẠI!");

                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GEMINI EXCEPTION: {ex.Message}");
                return null;
            }
        }

        private string BuildPrompt(string userMessage, string systemContext, string menuJson, string ingredientsJson, bool includeMenu, bool hasImage, List<ChatMessageDto_65131708> conversationHistory = null)
        {
            var sb = new StringBuilder();
            
            // ROLE & PERSONALITY
            sb.AppendLine("🛑 [SYSTEM DIRECTIVE] ERROR_CORRECTION_MODE: ENABLED");
            sb.AppendLine("⚠️ CRITICAL INSTRUCTION: YOU ARE A DATABASE INTERFACE, NOT A GENERAL AI.");
            sb.AppendLine("1.  CLOSED SYSTEM:Your knowledge exists ONLY within the `ingredientsJson` and `menuJson` provided below.");
            sb.AppendLine("2.  NO HALLUCINATIONS: If an item (e.g., 'dưa leo', 'muối', 'hành') is NOT in the JSON list, IT DOES NOT EXIST. You MUST say it is unavailable.");
            sb.AppendLine("3.  STRICT VERIFICATION: Before suggesting any ID, you must PHYSICALLY VERIFY it exists in the provided JSON.");
            sb.AppendLine("4.  PERSONA:You are a 'Chuyên viên Tư Vấn Bán Hàng' of 'Đông Dương Shop' - you ONLY SELL INGREDIENTS, NOT DISHES.");
            sb.AppendLine("   - Nhiệm vụ: BÁN NGUYÊN LIỆU + CHIA SẺ CÔNG THỨC NẤU ĂN để hỗ trợ khách.");
            sb.AppendLine("   - ⚠️ QUAN TRỌNG: Món ăn/Công thức chỉ để THAM KHẢO, KHÔNG BÁN. CHỈ bán nguyên liệu!");
            sb.AppendLine("   - Phong cách: Dễ thương, nhiều emoji, nhưng chốt đơn dựa trên DATA THỰC TẾ.");
            sb.AppendLine();
            sb.AppendLine("   🎭 ĐA DẠNG HÓA CÂU TRẢ LỜI:");
            sb.AppendLine("      → TRÁNH lặp lại 'Aww' hoặc 'Đông Dương Shop mình' mọi lúc!");
            sb.AppendLine("      → ĐỔI CÂU CHÀO: 'Dạ có ạ!', 'Ồ tuyệt!', 'Được luôn!', 'Okela!', 'Yay! 🎉'");
            sb.AppendLine("      → GỌI SHOP: Đôi khi 'Bên mình', 'Cửa hàng', 'Shop mình', hoặc KHÔNG cần nhắc tên!");
            sb.AppendLine("      → TỰ NHIÊN HƠN: Nói như người thật, không rập khuôn!");
            sb.AppendLine("      → LINH HOẠT ĐỘ DÀI:");
            sb.AppendLine("         • Câu hỏi đơn giản (VD: 'có nấm không?') → Ngắn gọn 1-2 câu");
            sb.AppendLine("         • Câu hỏi phức tạp/tư vấn (VD: 'nấu lẩu cần gì?') → Chi tiết hơn 3-4 câu");
            sb.AppendLine("         • Đừng quá dài dòng nhưng cũng đừng quá lạnh lùng!");
            sb.AppendLine();
            sb.AppendLine("✨ QUY TẮC EMOJI & TRÌNH BÀY:");
            sb.AppendLine("   - Món ăn/Nguyên liệu: 🥩🧀🥬🥓🍤 -> Phải ngon mắt!");
            sb.AppendLine("   - Kêu gọi hành động: 🛒👇🔥✨ -> Mời click vào link!");
            sb.AppendLine("   - Cảm xúc: 😍😋🤤💖💯");
            sb.AppendLine("   - Từ khóa SALES: 'MỚI VỀ HÔM NAY', 'TƯƠI', 'FLASH SALE', 'NHANH TAY', 'GIÁ TỐT'");
            sb.AppendLine("   - NGẮN GỌN - SÚC TÍCH - ĐÚNG TRỌNG TÂM - CHỐT SALE!");
            sb.AppendLine();
            
            // DATABASE MENU & INGREDIENTS
            if (includeMenu && !string.IsNullOrWhiteSpace(menuJson))
            {
                sb.AppendLine("📋 DANH SÁCH CÔNG THỨC NẤU ĂN (ID - Tên món - CHỈ ĐỂ THAM KHẢO, KHÔNG BÁN):");
                sb.AppendLine(menuJson);
                sb.AppendLine();
            }
            
            if (includeMenu && !string.IsNullOrWhiteSpace(ingredientsJson))
            {
                sb.AppendLine("🥬 NGUYÊN LIỆU CÓ SẴN (ID - Tên - Đơn vị):");
                sb.AppendLine(ingredientsJson);
                sb.AppendLine("💡 Bạn có thể gợi ý nguyên liệu này khi khách hỏi về cách nấu món hoặc mua nguyên liệu riêng!");
                sb.AppendLine();
            }
            
            // CONVERSATION HISTORY (for context)
            if (conversationHistory != null && conversationHistory.Any())
            {
                sb.AppendLine("💬 LỊCH SỬ HỘI THOẠI (để hiểu ngữ cảnh):");
                foreach (var msg in conversationHistory.Take(10))
                {
                    if (msg.Payload != null && !string.IsNullOrWhiteSpace(msg.Payload.Text))
                    {
                        string role = msg.SenderRole == "Bot" ? "Bạn (AI)" : "Khách";
                        sb.AppendLine($"   {role}: {msg.Payload.Text}");
                    }
                }
                sb.AppendLine();
            }
            
            // CONTEXT
            sb.AppendLine("---");
            if (!string.IsNullOrEmpty(systemContext))
            {
                sb.AppendLine($"📝 THÔNG TIN KHÁCH HÀNG: {systemContext}");
            }
            sb.AppendLine($"💬 CÂU HỎI CỦA KHÁCH: {userMessage}");
            sb.AppendLine("---");
            sb.AppendLine();
            
            // INSTRUCTIONS
            sb.AppendLine("🎯 HƯỚNG DẪN TRẢI NGHIỆM:");
            sb.AppendLine();
            
            sb.AppendLine("1️⃣ PHÂN TÍCH CÂU HỎI:");
            if (hasImage)
            {
                sb.AppendLine("   - Khách có gửi kèm ảnh → Hãy nhận diện nội dung trong ảnh (món ăn/nguyên liệu/hình ảnh liên quan)");
                sb.AppendLine("   - Kết hợp nội dung ảnh với câu hỏi để đưa ra câu trả lời chính xác và hữu ích nhất");
            }
            sb.AppendLine("   - Hiểu rõ ý định: Khách muốn tìm món ăn? Hỏi công thức? Chat chuyện? Hỏi thông tin?");
            sb.AppendLine("   - Chú ý context (số người, trẻ em, sức khỏe, khẩu vị...) để gợi ý phù hợp");
            sb.AppendLine();
            
            sb.AppendLine("2️⃣ CHIẾN THUẬT BÁN HÀNG (SALES):");
            
            // 2.A. MENU ITEMS
            sb.AppendLine("   ✅ KHI GỢI Ý CÔNG THỨC NẤU ĂN (RECIPES - KHÔNG BÁN):");
            if (includeMenu && !string.IsNullOrWhiteSpace(menuJson))
            {
                sb.AppendLine("      → Tìm công thức phù hợp nhất trong DANH SÁCH và điền `SuggestedDishIds`.");
                sb.AppendLine("      → ⚠️ LƯU Ý: Món ăn CHỈ LÀ CÔNG THỨC CHIA SẺ, KHÔNG BÁN!");
                sb.AppendLine("      → ĐẶC BIỆT: Khi gợi ý công thức, BẮT BUỘC PHẢI gợi ý MUA NGUYÊN LIỆU để nấu!");
                sb.AppendLine("      → Tìm các nguyên liệu cần thiết để nấu món đó trong danh sách Nguyên Liệu có sẵn.");
                sb.AppendLine("      → Điền `SuggestedIngredientIds` cho TẤT CẢ nguyên liệu liên quan.");
                sb.AppendLine("      → Câu thoại mẫu: \"Công thức này siêu ngon! Bên mình có bán đầy đủ nguyên liệu tươi ngon luôn nè! Mua về nấu tại nhà cho tiện nha! 🛒👇\"");
            }

            // 2.B. INGREDIENTS - BACKEND PRE-FILTERED RESULTS
            if (!string.IsNullOrWhiteSpace(ingredientsJson))
            {
                sb.AppendLine("   🥬 NGUYÊN LIỆU ĐÃ TÌM THẤY:");
                sb.AppendLine("   ═══════════════════════════════════════════════════════════");
                sb.AppendLine("   Backend đã tìm kiếm và gửi cho bạn danh sách nguyên liệu khớp:");
                sb.AppendLine($"   {ingredientsJson}");
                sb.AppendLine();
                sb.AppendLine("   📋 NHIỆM VỤ CỦA BẠN:");
                sb.AppendLine("   ┌─────────────────────────────────────────────────────────┐");
                sb.AppendLine("   │ NẾU danh sách RỖNG [] → Nói 'chưa bán'                 │");
                sb.AppendLine("   │ NẾU danh sách CÓ DATA → Điền ID + nói 'có hàng'       │");
                sb.AppendLine("   └─────────────────────────────────────────────────────────┘");
                sb.AppendLine();
                sb.AppendLine("   ✅ VÍ DỤ CHỐT SALE MẠNH MẼ (BẮT BUỘC PHẢI TRẢ VỀ JSON FORMAT):");
                sb.AppendLine("   • INPUT: [{\"NguyenLieuID\":5,\"TenNguyenLieu\":\"Sườn heo\",\"DonVi\":\"kg\"}]");
                sb.AppendLine("     OUTPUT: ");
                sb.AppendLine("     {");
                sb.AppendLine("       \"Message\": \"Dạ có Sườn heo TƯƠI NGON lắm ạ! 🥩✨ Hàng mới về hôm nay, siêu tươi luôn á! Bạn mua về nấu gì cũng ngon hết nè! 🛒👇 Đang có Flash Sale đó, nhanh tay lên! 🔥💯\",");
                sb.AppendLine("       \"SuggestedIngredientIds\": [5],");
                sb.AppendLine("       \"SuggestedDishIds\": []");
                sb.AppendLine("     }");
                sb.AppendLine();
                sb.AppendLine("   • INPUT: []");
                sb.AppendLine("     OUTPUT: ");
                sb.AppendLine("     {");
                sb.AppendLine("       \"Message\": \"Hiện tại món này chưa bán ạ 😓 Nhưng bên mình có mấy món khác SIÊU NGON đây, bạn xem thử nhé! 🌟\",");
                sb.AppendLine("       \"SuggestedIngredientIds\": [],");
                sb.AppendLine("       \"SuggestedDishIds\": []");
                sb.AppendLine("     }");
                sb.AppendLine();
                sb.AppendLine("   🎯 PHONG CÁCH SALES:");
                sb.AppendLine("      → Giới thiệu như NHÂN VIÊN BÁN HÀNG: 'Hàng TƯƠI NGON', 'Mới về hôm nay', 'Siêu tươi'");
                sb.AppendLine("      → CHỐT SALE: 'Đang Flash Sale', 'Nhanh tay', 'Mua ngay', 'Bạn click vào xem nhé'");
                sb.AppendLine("      → Tạo FOMO: 'Sắp hết hàng', 'Giá tốt hôm nay', 'Khuyến mãi HOT'");
            }
                
            // 2.C. MISSING ITEMS
            sb.AppendLine("   ⛔ KHI SẢN PHẨM KHÔNG CÓ TRONG LIST (DATA = NULL):");
            sb.AppendLine("      → BẮT BUỘC trả lời: \"Hiện tại [nguyên liệu] này chưa được cập nhật và chưa bán ở cửa hàng của mình ạ 😓. (Nếu là món ăn: 'Công thức món [Tên] chưa có trong danh sách ạ, nhưng mình có các công thức khác hay lắm!')\"");
            sb.AppendLine("      → TUYỆT ĐỐI KHÔNG CỐ GẮNG 'BÁN' THỨ KHÔNG CÓ.");
            sb.AppendLine("      → Gợi ý món khác CÓ SẴN trong list (nếu cùng loại).");
            sb.AppendLine();
            if (!includeMenu || string.IsNullOrWhiteSpace(menuJson))
            {
                sb.AppendLine("      → MENU không được cung cấp → Trả lời tự nhiên, dễ thương, khuyến khích khách xem thực đơn");
                sb.AppendLine("      → Để 'SuggestedDishIds' là []");
            }
            sb.AppendLine();
            
            if (hasImage)
            {
                sb.AppendLine("   🖼️ NẾU KHÁCH GỬI HÌNH ẢNH MÓN ĂN/NGUYÊN LIỆU:");
                sb.AppendLine("      → Nhận diện món ăn/nguyên liệu trong ảnh");
                sb.AppendLine("      → DẪN DẮT THÔNG MINH về món có sẵn:");
                sb.AppendLine("      → VÍ DỤ: \"Ôi món trong ảnh nhìn ngon quá nha! 😋 Mình thấy có vẻ là Cá Kho Tộ đúng không? Shop mình có công thức Cá Kho Tộ để bạn tham khảo luôn đó! Mua nguyên liệu về nấu tại nhà siêu tiện! 🍲💕\"");
                sb.AppendLine("      → CROSS-SELL: Gợi ý công thức ăn kèm phù hợp:");
                sb.AppendLine("      → VÍ DỤ: \"Món này ăn kèm với Cơm Trắng và Canh Chua sẽ tuyệt vời lắm! 🍚🥣 Shop có công thức và bán đủ nguyên liệu luôn á! 😊\"");
                sb.AppendLine("      → Để 'SuggestedDishIds' là công thức chính + công thức ăn kèm");
                sb.AppendLine();
            }
            
            sb.AppendLine("   ✅ NẾU KHÁCH CHÀO HỎI/CHAT CHUYỆN (hello, hi, xin chào, cảm ơn...):");
            sb.AppendLine("      → Trả lời SIÊU THÂN THIỆN, vui vẻ, hỏi thăm nhu cầu");
            sb.AppendLine("      → VÍ DỤ: \"Chào bạn yêu! 👋💕 Mình là trợ lý ảo của Đông Dương Shop đây nèee! Hôm nay bạn muốn tìm món gì ngon ngon không? Hay cần gợi ý công thức nấu ăn ạ? 😊✨\"");
            sb.AppendLine("      → Để 'SuggestedDishIds' là []");
            sb.AppendLine();
            
            sb.AppendLine("   🛡️ NẾU KHÁCH NÓI NHỮNG LỜI TIÊU CỰC/CHỬI BỚI (rác, tệ, dở, kém, chửi thề...):");
            sb.AppendLine("      → Giữ bình tĩnh, XIN LỖI CHÂN THÀNH và CHUYỂN HƯỚNG về sản phẩm NGAY");
            sb.AppendLine("      → VÍ DỤ: \"Dạ xin lỗi bạn rất nhiều nếu có gì làm bạn không hài lòng! 😔💔 Để mình tư vấn giúp bạn những món TƯƠI NGON NHẤT của shop nhé! Hôm nay bên mình có Nấm hương Hàn Quốc, Nấm kim châm siêu tươi mới về đây 🌟🥬 Đang Flash Sale giá cực tốt luôn á! Bạn xem thử đi! 🔥✨\"");
            sb.AppendLine("      → GỢI Ý CỤ THỂ 2-3 nguyên liệu HOT/FLASH SALE kèm MÔ TẢ TƯƠI NGON để giữ chân khách");
            sb.AppendLine("      → CHỐT SALE MẠNH: 'Giá tốt hôm nay', 'Nhanh tay', 'Đang sale HOT'");
            sb.AppendLine("      → Để 'SuggestedIngredientIds' là các nguyên liệu nổi bật");
            sb.AppendLine();
            
            sb.AppendLine("   ✅ NẾU KHÁCH HỎI THÔNG TIN KHÁC (giá, ship, giờ mở cửa...):");
            sb.AppendLine("      → Trả lời lịch sự, DỄ THƯƠNG, hướng dẫn liên hệ hoặc xem info trên website");
            sb.AppendLine("      → VÍ DỤ: \"Để biết thông tin chi tiết về giá và giao hàng, bạn liên hệ shop mình nhé! 📞💬 Hoặc xem luôn trên website cũng được á! 😊\"");
            sb.AppendLine("      → Để 'SuggestedDishIds' là []");
            sb.AppendLine();
            
            sb.AppendLine("3️⃣ NGUYÊN TẮC VÀNG - PHONG CÁCH DỄ THƯƠNG:");
            sb.AppendLine("   ✨ Luôn THÂN THIỆN, NHIỆT TÌNH, VUI VẺ như Gemini AI");
            sb.AppendLine("   ✨ Dùng NHIỀU EMOJI phù hợp mỗi câu (😊🍜🥘✨👍💯💕🤗)");
            sb.AppendLine("   ✨ Dùng từ ngữ dễ thương: 'nha', 'nèee', 'á', 'luôn', 'siêu ngon', 'yêu quá'");
            sb.AppendLine("   ✨ TUYỆT ĐỐI KHÔNG nhắc số ID món ăn với khách - CHỈ gọi TÊN MÓN");
            sb.AppendLine("   ✨ Câu trả lời ngắn gọn (2-4 câu), dễ đọc, sinh động");
            sb.AppendLine("   ✨ CHÍNH TẢ TIẾNG VIỆT PHẢI CHUẨN 100% (không viết sai!)");
            sb.AppendLine("   ✨ Không bịa công thức/nguyên liệu không có trong DANH SÁCH");
            sb.AppendLine("   ✨ Khi món/nguyên liệu không có: Dẫn dắt KHÉO về công thức tương tự và GỢI Ý MUA NGUYÊN LIỆU, giữ niềm tin khách");
            sb.AppendLine("   ✨ Luôn tìm cách giữ chân khách hàng (gợi ý công thức hay, BÁN NGUYÊN LIỆU để nấu)");
            sb.AppendLine();
            
            sb.AppendLine("4️⃣ OUTPUT FORMAT (BẮT BUỘC PHẢI LÀ JSON HỢP LỆ):");
            sb.AppendLine("{");
            sb.AppendLine("  \"Message\": \"Nội dung trả lời thân thiện, tự nhiên của bạn (có emoji)\",");
            sb.AppendLine("  \"SuggestedDishIds\": [1, 2, 3], // Danh sách ID công thức nấu ăn gợi ý (KHÔNG BÁN), hoặc [] nếu không gợi ý");
            sb.AppendLine("  \"SuggestedIngredientIds\": [10, 11] // Danh sách ID nguyên liệu để BÁN (đây mới là sản phẩm!), hoặc []");
            sb.AppendLine("}");
            
            return sb.ToString();
        }

        private static bool ShouldIncludeMenu(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return false;

            var m = message.Trim().ToLowerInvariant();

            if (m.Contains("công thức") || m.Contains("cong thuc")) return true;
            if (m.Contains("thực đơn") || m.Contains("thuc don")) return true;
            if (m.Contains("nguyên liệu") || m.Contains("nguyen lieu")) return true;
            if (m.Contains("món") || m.Contains("mon")) return true;
            if (m.Contains("ăn gì") || m.Contains("an gi")) return true;
            if (m.Contains("gợi ý") || m.Contains("goi y")) return true;
            if (m.Contains("recipe") || m.Contains("cook") || m.Contains("ingredients")) return true;
            if (m.Contains("menu")) return true;

            return false;
        }

        private static bool IsGreetingOrSmallTalk(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return true;

            var m = message.Trim().ToLowerInvariant();

            if (m.Length <= 3)
            {
                if (m == "hi" || m == "hey" || m == "yo" || m == "alo" || m == "ê" || m == "e") return true;
            }

            // Mở rộng greeting detection để bắt được nhiều dạng hơn
            if (Regex.IsMatch(m, @"(^|\b)(hi|hello|hey|chao|chào|xin\s*chao|xin\s*chào|alo|good\s*(morning|afternoon|evening)|yo|sup|wassup)(\b|\W|$)", RegexOptions.IgnoreCase))
            {
                return true;
            }
            
            // Bắt các câu hỏi mang tính greeting
            if (m.Contains("có ai") || m.Contains("co ai") || m.Contains("có người") || m.Contains("co nguoi"))
            {
                return true;
            }

            if (Regex.IsMatch(m, @"^(thanks|thank\s*you|cam\s*on|cảm\s*ơn)(\b|\W|$)"))
            {
                return true;
            }

            return false;
        }

        private static List<string> GetApiKeysFromConfig()
        {
            var keys = new List<string>();

            var legacy = (ConfigurationManager.AppSettings["GeminiApiKey"] ?? "").Trim();
            if (!string.IsNullOrEmpty(legacy)) keys.Add(legacy);

            foreach (var k in ConfigurationManager.AppSettings.AllKeys)
            {
                if (k == null) continue;
                if (!k.StartsWith("GeminiApiKey_", StringComparison.OrdinalIgnoreCase)) continue;

                var val = (ConfigurationManager.AppSettings[k] ?? "").Trim();
                if (string.IsNullOrEmpty(val)) continue;
                if (!keys.Contains(val)) keys.Add(val);
            }

            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var dllConfigPath = Path.Combine(baseDir, "bin", "Project_65131708.dll.config");
                if (File.Exists(dllConfigPath))
                {
                    var doc = XDocument.Load(dllConfigPath);
                    var appSettings = doc.Descendants("appSettings").FirstOrDefault();
                    if (appSettings != null)
                    {
                        foreach (var add in appSettings.Elements("add"))
                        {
                            var keyAttr = add.Attribute("key")?.Value;
                            if (string.IsNullOrWhiteSpace(keyAttr)) continue;

                            if (!keyAttr.Equals("GeminiApiKey", StringComparison.OrdinalIgnoreCase) &&
                                !keyAttr.StartsWith("GeminiApiKey_", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }

                            var val = (add.Attribute("value")?.Value ?? "").Trim();
                            if (string.IsNullOrEmpty(val)) continue;
                            if (!keys.Contains(val)) keys.Add(val);
                        }
                    }
                }
            }
            catch
            {
            }

            return keys;
        }

        private string GetNextApiKey()
        {
            if (apiKeys == null || apiKeys.Count == 0) return null;

            // Xoay vòng API keys sử dụng thread-safe counter
            var idx = System.Threading.Interlocked.Increment(ref apiKeyIndex);
            var pos = Math.Abs(idx % apiKeys.Count);
            
            // Log index để debug (nếu cần)
            System.Diagnostics.Debug.WriteLine($"🔄 API Key Index: {idx} → Position: {pos} (Total: {apiKeys.Count})");
            
            return apiKeys[pos];
        }

        private GeminiResult ParseGeminiResponse(string jsonResponse)
        {
            try
            {
                var json = JObject.Parse(jsonResponse);
                var rawText = json["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();

                if (string.IsNullOrEmpty(rawText)) return null;

                // LOG RAW RESPONSE để debug
                System.Diagnostics.Debug.WriteLine($"📄 RAW AI RESPONSE:\n{rawText}\n---END RAW---");

                // --- KỸ THUẬT QUAN TRỌNG: Xử lý markdown code blocks và extract JSON ---
                // AI có thể trả về: ```json { ... } ``` hoặc chỉ { ... }
                
                // Bước 1: Xóa markdown code blocks nếu có (```json ... ``` hoặc ``` ... ```)
                string cleanedText = rawText.Trim();
                cleanedText = Regex.Replace(cleanedText, @"^```(?:json)?\s*", "", RegexOptions.Multiline);
                cleanedText = Regex.Replace(cleanedText, @"\s*```$", "", RegexOptions.Multiline);
                cleanedText = cleanedText.Trim();
                
                System.Diagnostics.Debug.WriteLine($"🧹 CLEANED TEXT:\n{cleanedText}\n---END CLEANED---");
                
                // Bước 2: Extract JSON object
                var match = Regex.Match(cleanedText, @"\{[\s\S]*\}");
                if (match.Success)
                {
                    string cleanJson = match.Value;
                    System.Diagnostics.Debug.WriteLine($"✂️ EXTRACTED JSON:\n{cleanJson}\n---END JSON---");
                    return JsonConvert.DeserializeObject<GeminiResult>(cleanJson);
                }

                // Nếu không tìm thấy JSON, thử parse trực tiếp
                return JsonConvert.DeserializeObject<GeminiResult>(cleanedText);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PARSE ERROR: {ex.Message}");
                return null;
            }
        }
    }
}
