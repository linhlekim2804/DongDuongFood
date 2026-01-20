using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Project_65131708.Models;

namespace Project_65131708.Services
{
    /// <summary>
    /// Service để kiểm tra nội dung có chứa từ vi phạm hay không
    /// </summary>
    public class ProfanityFilterService
    {
        private readonly QLKDNLTPDD_65131708Entities db;

        public ProfanityFilterService(QLKDNLTPDD_65131708Entities context)
        {
            db = context;
        }

        /// <summary>
        /// Kiểm tra nội dung có chứa từ vi phạm
        /// </summary>
        /// <param name="content">Nội dung cần kiểm tra</param>
        /// <returns>Kết quả kiểm tra</returns>
        public ProfanityCheckResult CheckContent(string content)
        {
            var result = new ProfanityCheckResult
            {
                ContainsProfanity = false,
                ViolatedWords = new List<string>()
            };

            // Nếu content rỗng, không cần kiểm tra
            if (string.IsNullOrWhiteSpace(content))
            {
                return result;
            }

            // Chuẩn hóa content: lowercase, loại bỏ dấu tiếng Việt
            string normalizedContent = NormalizeVietnamese(content.ToLower());

            // Lấy danh sách từ vi phạm từ database
            var bannedWords = db.TuViPhams.ToList();

            foreach (var bannedWord in bannedWords)
            {
                if (string.IsNullOrWhiteSpace(bannedWord.TuKhoa))
                    continue;

                string normalizedBannedWord = NormalizeVietnamese(bannedWord.TuKhoa.ToLower());

                // Kiểm tra xem từ vi phạm có trong content không
                // Sử dụng word boundary để tránh match substring
                string pattern = @"\b" + Regex.Escape(normalizedBannedWord) + @"\b";
                
                if (Regex.IsMatch(normalizedContent, pattern, RegexOptions.IgnoreCase))
                {
                    result.ContainsProfanity = true;
                    result.ViolatedWords.Add(bannedWord.TuKhoa);
                }
            }

            return result;
        }

        /// <summary>
        /// Loại bỏ dấu tiếng Việt để so khớp tốt hơn
        /// </summary>
        private string NormalizeVietnamese(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            // Bảng chuyển đổi các ký tự có dấu sang không dấu
            string[] vietnameseSigns = new string[]
            {
                "aAeEoOuUiIdDyY",
                "áàạảãâấầậẩẫăắằặẳẵ",
                "ÁÀẠẢÃÂẤẦẬẨẪĂẮẰẶẲẴ",
                "éèẹẻẽêếềệểễ",
                "ÉÈẸẺẼÊẾỀỆỂỄ",
                "óòọỏõôốồộổỗơớờợởỡ",
                "ÓÒỌỎÕÔỐỒỘỔỖƠỚỜỢỞỠ",
                "úùụủũưứừựửữ",
                "ÚÙỤỦŨƯỨỪỰỬỮ",
                "íìịỉĩ",
                "ÍÌỊỈĨ",
                "đ",
                "Đ",
                "ýỳỵỷỹ",
                "ÝỲỴỶỸ"
            };

            for (int i = 1; i < vietnameseSigns.Length; i++)
            {
                for (int j = 0; j < vietnameseSigns[i].Length; j++)
                {
                    text = text.Replace(vietnameseSigns[i][j], vietnameseSigns[0][i - 1]);
                }
            }

            return text;
        }
    }

    /// <summary>
    /// Kết quả kiểm tra từ vi phạm
    /// </summary>
    public class ProfanityCheckResult
    {
        /// <summary>
        /// Có chứa từ vi phạm hay không
        /// </summary>
        public bool ContainsProfanity { get; set; }

        /// <summary>
        /// Danh sách các từ vi phạm được tìm thấy
        /// </summary>
        public List<string> ViolatedWords { get; set; }
    }
}
