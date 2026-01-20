using Project_65131708.Models; // Ðã d?i
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Project_65131708.Models 
{
    public class DonHangViewModel_65131708
    {
        public DonHang DonHangMaster { get; set; }
        [Required(ErrorMessage = "Ðon hàng phải có ít nhất một nguyên liệu.")]
        public List<DonHang_ChiTiet> ChiTietItems { get; set; }
    }
}
