using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Project_65131708.Models 
{
    public class HomepageViewModel_65131708
    {
        public List<MonAn> MonAnMoi { get; set; }
        public List<NguyenLieu> NguyenLieuMoi { get; set; }
        public List<MonAn> MonAnGiamGia { get; set; }
        public List<NguyenLieu> NguyenLieuGiamGia { get; set; }
        public List<DanhMucNguyenLieu> DanhMucs { get; set; }
        public List<TinTuc> TinTucs { get; set; }
    }
}
