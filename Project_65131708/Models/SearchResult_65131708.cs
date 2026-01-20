using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Project_65131708.Models
{
    /// <summary>
    /// DTO for federated search results grouped by category
    /// </summary>
    public class SearchResult_65131708
    {
        public List<SearchItemDTO> SanPhams { get; set; }
        public List<SearchItemDTO> CongThucs { get; set; }
        public List<SearchItemDTO> TinTucs { get; set; }

        // REMOVED: public List<SearchItemDTO> TinTucs { get; set; } - As requested by user

        public SearchResult_65131708()
        {
            SanPhams = new List<SearchItemDTO>();
            CongThucs = new List<SearchItemDTO>();
            TinTucs = new List<SearchItemDTO>();
        }
    }

    /// <summary>
    /// Individual search result item
    /// </summary>
    public class SearchItemDTO
    {
        public string Type { get; set; }      // "SanPham", "CongThuc"
        public long Id { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }
        public string ExtraInfo { get; set; } // Price for products, difficulty for recipes
        public string Url { get; set; }
    }
}
